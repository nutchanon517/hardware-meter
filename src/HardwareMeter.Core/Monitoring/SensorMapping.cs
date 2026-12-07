using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Core.Monitoring;

/// <summary>
/// Maps raw Sensors to Metric Readings. Rules are confirmed against this PC's real Sensors
/// (prototype/FINDINGS.md): Sensors are matched by hardware type + Sensor type + Sensor name.
/// </summary>
internal static class SensorMapping
{
    public static Reading Map(Metric metric, SensorSnapshot snapshot, DateTimeOffset at)
    {
        var rule = RuleFor(metric);

        // Checked first: without PawnIO some Sensors read a misleading 0 instead of null (CPU power).
        if (rule.NeedsPawnIo && !snapshot.PawnIoInstalled)
            return Unavailable(Unavailability.PawnIoNotInstalled);

        var value = rule.Value(snapshot.Sensors);
        if (value.Reason is { } valueReason)
            return Unavailable(valueReason);
        if (rule.Total is null)
            return new Reading(at, value.Value * rule.Scale);

        var total = rule.Total(snapshot.Sensors);
        if (total.Reason is { } totalReason)
            return Unavailable(totalReason);
        return new Reading(at, value.Value * rule.Scale) { Total = total.Value * rule.Scale };

        Reading Unavailable(Unavailability reason) => new(at, null,
            reason == Unavailability.NoValue && rule.NeedsPawnIo ? Unavailability.PawnIoFailedToLoad : reason);
    }

    /// <summary>A value read from Sensors in their raw unit, or why there is none.</summary>
    private readonly record struct SensorValue(double? Value, Unavailability? Reason);

    /// <summary>Reads one raw value from a snapshot's Sensors.</summary>
    private delegate SensorValue SensorReader(IReadOnlyList<Sensor> sensors);

    /// <param name="Value">Reads the raw value.</param>
    /// <param name="Scale">Converts the raw unit to the Metric's unit.</param>
    /// <param name="NeedsPawnIo">The Sensors only have values when the PawnIO driver is installed (prototype/FINDINGS.md).</param>
    /// <param name="Total">For a used/total Metric, reads the raw total.</param>
    private sealed record Rule(SensorReader Value, double Scale = 1, bool NeedsPawnIo = false, SensorReader? Total = null);

    private const double MegaToGiga = 1e-3;

    // VRAM Sensors report MiB; shown in binary GB to match Task Manager (prototype/FINDINGS.md).
    private const double MebiToGibi = 1.0 / 1024;

    // Only the discrete GPU is shown: the integrated "GpuIntel" never produces a Metric.
    private static readonly string[] DiscreteGpu = ["GpuNvidia", "GpuAmd"];

    private static Rule RuleFor(Metric metric)
    {
        if (metric == MetricCatalogue.CpuUsage)
            return new(One("Cpu", "Load", "CPU Total"));
        if (metric == MetricCatalogue.CpuPackageTemperature)
            return new(One("Cpu", "Temperature", "CPU Package"), NeedsPawnIo: true);
        if (metric == MetricCatalogue.CpuClock)
            return new(MeanOf("Cpu", "Clock", IsCoreClock), MegaToGiga, NeedsPawnIo: true);
        if (metric == MetricCatalogue.CpuPower)
            return new(One("Cpu", "Power", "CPU Package"), NeedsPawnIo: true);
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
        throw new ArgumentOutOfRangeException(nameof(metric), metric, "No mapping for this Metric.");
    }

    // "P-Core #1", "E-Core #4"; excludes "Bus Speed".
    private static bool IsCoreClock(string name) =>
        name.StartsWith("P-Core #", StringComparison.Ordinal) || name.StartsWith("E-Core #", StringComparison.Ordinal);

    /// <summary>The first Sensor with this hardware type, Sensor type and name.</summary>
    private static SensorReader One(string hardwareType, string sensorType, string name) =>
        One([hardwareType], sensorType, name);

    /// <summary>The first Sensor with any of these hardware types, this Sensor type and name.</summary>
    private static SensorReader One(string[] hardwareTypes, string sensorType, string name) => sensors =>
    {
        var sensor = sensors.FirstOrDefault(s => hardwareTypes.Any(type => s.Is(type, sensorType, name)));
        if (sensor is null)
            return new(null, Unavailability.NoSensor);
        return sensor.Value is { } value && float.IsFinite(value)
            ? new(value, null)
            : new(null, Unavailability.NoValue);
    };

    /// <summary>
    /// The mean of every matching Sensor. If any of them has no value there is none, since an average of
    /// only some of them would be misleading.
    /// </summary>
    private static SensorReader MeanOf(string hardwareType, string sensorType, Func<string, bool> name) => sensors =>
    {
        var matching = sensors
            .Where(s => s.HardwareType == hardwareType && s.SensorType == sensorType && name(s.Name))
            .ToList();
        if (matching.Count == 0)
            return new(null, Unavailability.NoSensor);
        if (matching.Any(s => s.Value is not { } v || !float.IsFinite(v)))
            return new(null, Unavailability.NoValue);
        return new(matching.Average(s => (double)s.Value!.Value), null);
    };
}
