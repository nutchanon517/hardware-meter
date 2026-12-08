using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Core.Monitoring;

/// <summary>
/// Maps raw Sensors to Metric Readings. Rules are confirmed against this PC's real Sensors
/// (prototype/FINDINGS.md): Sensors are matched by their library hardware item + Sensor type + Sensor name.
/// </summary>
internal static class SensorMapping
{
    public static Reading Map(Metric metric, SensorSnapshot snapshot, DateTimeOffset at)
    {
        var rule = RuleFor(metric);

        // Checked first: without PawnIO some Sensors read a misleading 0 instead of null (CPU power).
        if (rule.NeedsPawnIo && !snapshot.PawnIoInstalled)
            return Unavailable(Unavailability.PawnIoNotInstalled);

        var value = rule.Value(snapshot);
        if (value.Reason is { } valueReason)
            return Unavailable(valueReason);
        if (rule.Total is null)
            return new Reading(at, value.Value * rule.Scale);

        var total = rule.Total(snapshot);
        if (total.Reason is { } totalReason)
            return Unavailable(totalReason);
        return new Reading(at, value.Value * rule.Scale) { Total = total.Value * rule.Scale };

        Reading Unavailable(Unavailability reason) => new(at, null,
            reason == Unavailability.NoValue && rule.NeedsPawnIo ? Unavailability.PawnIoFailedToLoad : reason);
    }

    /// <summary>A value read from Sensors in their raw unit, or why there is none.</summary>
    private readonly record struct SensorValue(double? Value, Unavailability? Reason);

    /// <summary>Reads one raw value from a snapshot.</summary>
    private delegate SensorValue SensorReader(SensorSnapshot snapshot);

    /// <summary>Whether a Sensor belongs to the library hardware item(s) a Metric reads from, such as the system disk.</summary>
    private delegate bool HardwareFilter(Sensor sensor, SensorSnapshot snapshot);

    /// <param name="Value">Reads the raw value.</param>
    /// <param name="Scale">Converts the raw unit to the Metric's unit.</param>
    /// <param name="NeedsPawnIo">The Sensors only have values when the PawnIO driver is installed (prototype/FINDINGS.md).</param>
    /// <param name="Total">For a used/total Metric, reads the raw total.</param>
    private sealed record Rule(SensorReader Value, double Scale = 1, bool NeedsPawnIo = false, SensorReader? Total = null);

    private const double MegaToGiga = 1e-3;

    // Sizes are shown in binary units to match Task Manager (prototype/FINDINGS.md). VRAM Sensors report
    // MiB, RAM Sensors GiB, disk space Sensors decimal GB, and disk throughput Sensors B/s.
    private const double MebiToGibi = 1.0 / 1024;
    private const double GigaToGibi = 1e9 / (1L << 30);
    private const double BytesToMebibytes = 1.0 / (1 << 20);

    // Network speeds are shown in decimal megabits per second, as network speeds usually are.
    private const double BytesToMegabits = 8 / 1e6;

    private static readonly HardwareFilter Cpu = OfType("Cpu");

    // Only the discrete GPU is shown: the integrated "GpuIntel" never produces a Metric.
    private static readonly HardwareFilter DiscreteGpu = OfType("GpuNvidia", "GpuAmd");

    // "/ram" is physical memory; "Virtual Memory" ("/vram") has Sensors with the same names.
    private static readonly HardwareFilter PhysicalMemory = (s, _) =>
        s.HardwareType == "Memory" && s.HardwareIdentifier == "/ram";

    private static readonly HardwareFilter SystemDisk = (s, snapshot) =>
        s.HardwareType == "Storage" && s.HardwareIdentifier == snapshot.SystemDisk;

    // Excludes adapters that are down and the filter-driver layers, which repeat their adapter's traffic.
    private static readonly HardwareFilter ActiveNetworkAdapters = (s, snapshot) =>
        s.HardwareType == "Network" && snapshot.ActiveNetworkAdapters?.Contains(s.HardwareIdentifier) == true;

    private static Rule RuleFor(Metric metric)
    {
        if (metric == MetricCatalogue.CpuUsage)
            return new(One(Cpu, "Load", "CPU Total"));
        if (metric == MetricCatalogue.CpuPackageTemperature)
            return new(One(Cpu, "Temperature", "CPU Package"), NeedsPawnIo: true);
        if (metric == MetricCatalogue.CpuClock)
            return new(MeanOf(Cpu, "Clock", IsCoreClock), MegaToGiga, NeedsPawnIo: true);
        if (metric == MetricCatalogue.CpuPower)
            return new(One(Cpu, "Power", "CPU Package"), NeedsPawnIo: true);
        if (metric == MetricCatalogue.GpuUsage)
            return new(One(DiscreteGpu, "Load", "GPU Core"));
        if (metric == MetricCatalogue.GpuCoreTemperature)
            return new(One(DiscreteGpu, "Temperature", "GPU Core"));
        if (metric == MetricCatalogue.GpuMemoryJunctionTemperature)
            return new(One(DiscreteGpu, "Temperature", "GPU Memory Junction"));
        if (metric == MetricCatalogue.GpuVram)
        {
            return new(
                One(DiscreteGpu, "SmallData", "GPU Memory Used"),
                MebiToGibi,
                Total: One(DiscreteGpu, "SmallData", "GPU Memory Total"));
        }
        if (metric == MetricCatalogue.GpuPower)
            return new(One(DiscreteGpu, "Power", "GPU Package"));
        if (metric == MetricCatalogue.RamUsed)
        {
            // There is no total Sensor: used + available is the installed memory.
            var used = One(PhysicalMemory, "Data", "Memory Used");
            return new(used, Total: Sum(used, One(PhysicalMemory, "Data", "Memory Available")));
        }
        if (metric == MetricCatalogue.RamUsage)
            return new(One(PhysicalMemory, "Load", "Memory"));
        if (metric == MetricCatalogue.DiskSpace)
        {
            // The space of the whole disk holding the system drive, which includes its recovery and EFI
            // partitions (prototype/FINDINGS.md).
            var total = One(SystemDisk, "Data", "Total Space");
            return new(
                Difference(total, One(SystemDisk, "Data", "Free Space")),
                GigaToGibi,
                Total: total);
        }
        if (metric == MetricCatalogue.DiskRead)
            return new(One(SystemDisk, "Throughput", "Read Rate"), BytesToMebibytes);
        if (metric == MetricCatalogue.DiskWrite)
            return new(One(SystemDisk, "Throughput", "Write Rate"), BytesToMebibytes);
        if (metric == MetricCatalogue.DiskTemperature)
            return new(One(SystemDisk, "Temperature", "Composite Temperature"));
        if (metric == MetricCatalogue.NetworkDownload)
            return new(NetworkSpeed("Download Speed"), BytesToMegabits);
        if (metric == MetricCatalogue.NetworkUpload)
            return new(NetworkSpeed("Upload Speed"), BytesToMegabits);
        throw new ArgumentOutOfRangeException(nameof(metric), metric, "No mapping for this Metric.");
    }

    // "P-Core #1", "E-Core #4"; excludes "Bus Speed".
    private static bool IsCoreClock(string name) =>
        name.StartsWith("P-Core #", StringComparison.Ordinal) || name.StartsWith("E-Core #", StringComparison.Ordinal);

    private static HardwareFilter OfType(params string[] hardwareTypes) => (s, _) => hardwareTypes.Contains(s.HardwareType);

    /// <summary>The first matching Sensor with this Sensor type and name.</summary>
    private static SensorReader One(HardwareFilter hardware, string sensorType, string name) => snapshot =>
    {
        var sensor = snapshot.Sensors.FirstOrDefault(s => hardware(s, snapshot) && s.SensorType == sensorType && s.Name == name);
        if (sensor is null)
            return new(null, Unavailability.NoSensor);
        return HasValue(sensor) ? new(sensor.Value!.Value, null) : new(null, Unavailability.NoValue);
    };

    /// <summary>
    /// The total speed of the active network adapters. With none active the PC is offline, so it is 0; when
    /// they couldn't be found, the Sensors couldn't be read.
    /// </summary>
    private static SensorReader NetworkSpeed(string name)
    {
        var sum = AllOf(ActiveNetworkAdapters, "Throughput", n => n == name, values => values.Sum(), whenNone: 0);
        return snapshot => snapshot.ActiveNetworkAdapters is null ? new(null, Unavailability.ReadFailed) : sum(snapshot);
    }

    /// <summary>The mean of every matching Sensor.</summary>
    private static SensorReader MeanOf(HardwareFilter hardware, string sensorType, Func<string, bool> name) =>
        AllOf(hardware, sensorType, name, values => values.Average());

    /// <summary>
    /// Combines every matching Sensor. If any of them has no value there is none, since a result from only
    /// some of them would be misleading. If none match, the result is <paramref name="whenNone"/>, or
    /// "no sensor" without one.
    /// </summary>
    private static SensorReader AllOf(
        HardwareFilter hardware,
        string sensorType,
        Func<string, bool> name,
        Func<IEnumerable<double>, double> combine,
        double? whenNone = null) =>
        snapshot =>
        {
            var matching = snapshot.Sensors
                .Where(s => hardware(s, snapshot) && s.SensorType == sensorType && name(s.Name))
                .ToList();
            if (matching.Count == 0)
                return whenNone is { } none ? new(none, null) : new(null, Unavailability.NoSensor);
            if (!matching.All(HasValue))
                return new(null, Unavailability.NoValue);
            return new(combine(matching.Select(s => (double)s.Value!.Value)), null);
        };

    private static SensorReader Sum(SensorReader a, SensorReader b) => Combine(a, b, (x, y) => x + y);

    private static SensorReader Difference(SensorReader a, SensorReader b) => Combine(a, b, (x, y) => x - y);

    private static SensorReader Combine(SensorReader a, SensorReader b, Func<double, double, double> op) => snapshot =>
    {
        var x = a(snapshot);
        if (x.Reason is not null)
            return x;
        var y = b(snapshot);
        if (y.Reason is not null)
            return y;
        return new(op(x.Value!.Value, y.Value!.Value), null);
    };

    private static bool HasValue(Sensor sensor) => sensor.Value is { } value && float.IsFinite(value);
}
