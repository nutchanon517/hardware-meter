namespace HardwareMeter.Core.Sensors;

/// <summary>
/// One raw Sensor as the hardware library reports it. Names differ per machine; only Metrics are shown.
/// <see cref="HardwareType"/> and <see cref="SensorType"/> use LibreHardwareMonitorLib's enum names
/// (for example "Cpu", "GpuNvidia"; "Load", "Temperature").
/// </summary>
public sealed record Sensor(
    string HardwareType,
    string HardwareName,
    string SensorType,
    string Name,
    string Identifier,
    float? Value)
{
    /// <summary>True when this Sensor has the given hardware type, Sensor type and name.</summary>
    public bool Is(string hardwareType, string sensorType, string name) =>
        HardwareType == hardwareType && SensorType == sensorType && Name == name;
}

/// <summary>A flat snapshot of every Sensor, plus whether the PawnIO driver is installed.</summary>
public sealed record SensorSnapshot(IReadOnlyList<Sensor> Sensors, bool PawnIoInstalled);

/// <summary>
/// The hardware boundary. Production reads LibreHardwareMonitorLib; tests use a scripted fake.
/// </summary>
public interface ISensorSource
{
    /// <summary>Refreshes the hardware and returns the current Sensors.</summary>
    SensorSnapshot Read();
}
