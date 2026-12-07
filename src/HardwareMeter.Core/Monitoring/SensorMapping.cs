using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Core.Monitoring;

/// <summary>
/// Maps raw Sensors to Metric values. Rules are confirmed against this PC's real Sensors
/// (prototype/FINDINGS.md): Sensors are matched by hardware type + Sensor type + Sensor name.
/// </summary>
internal static class SensorMapping
{
    public static double? Map(Metric metric, SensorSnapshot snapshot)
    {
        if (metric == MetricCatalogue.CpuUsage)
            return Find(snapshot, "Cpu", "Load", "CPU Total");
        if (metric == MetricCatalogue.CpuPackageTemperature)
            return Find(snapshot, "Cpu", "Temperature", "CPU Package");
        throw new ArgumentOutOfRangeException(nameof(metric), metric, "No mapping for this Metric.");
    }

    private static double? Find(SensorSnapshot snapshot, string hardwareType, string sensorType, string name)
    {
        var value = snapshot.Sensors.FirstOrDefault(s => s.Is(hardwareType, sensorType, name))?.Value;
        return value is { } v && float.IsFinite(v) ? v : null;
    }
}
