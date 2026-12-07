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
        var (hardwareType, sensorType, name, needsPawnIo) = SensorFor(metric);

        // Checked first: without PawnIO some Sensors read a misleading 0 instead of null (CPU power).
        if (needsPawnIo && !snapshot.PawnIoInstalled)
            return Unavailable(Unavailability.PawnIoNotInstalled);

        var sensor = snapshot.Sensors.FirstOrDefault(s => s.Is(hardwareType, sensorType, name));
        if (sensor is null)
            return Unavailable(Unavailability.NoSensor);
        if (sensor.Value is not { } value || !float.IsFinite(value))
            return Unavailable(needsPawnIo ? Unavailability.PawnIoFailedToLoad : Unavailability.NoValue);
        return new Reading(at, value);

        Reading Unavailable(Unavailability reason) => new(at, null, reason);
    }

    // NeedsPawnIo: the Sensor only has a value when the PawnIO driver is installed (prototype/FINDINGS.md).
    private static (string HardwareType, string SensorType, string Name, bool NeedsPawnIo) SensorFor(Metric metric)
    {
        if (metric == MetricCatalogue.CpuUsage)
            return ("Cpu", "Load", "CPU Total", false);
        if (metric == MetricCatalogue.CpuPackageTemperature)
            return ("Cpu", "Temperature", "CPU Package", true);
        throw new ArgumentOutOfRangeException(nameof(metric), metric, "No mapping for this Metric.");
    }
}
