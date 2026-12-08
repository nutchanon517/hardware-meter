namespace HardwareMeter.Core.Sensors;

/// <summary>
/// One raw Sensor as the hardware library reports it. Names differ per machine; only Metrics are shown.
/// <see cref="HardwareType"/> and <see cref="SensorType"/> use LibreHardwareMonitorLib's enum names
/// (for example "Cpu", "GpuNvidia"; "Load", "Temperature"). <see cref="HardwareIdentifier"/> is the
/// library's identifier for the hardware item the Sensor belongs to (for example "/nvme/0").
/// </summary>
public sealed record Sensor(
    string HardwareType,
    string HardwareName,
    string HardwareIdentifier,
    string SensorType,
    string Name,
    string Identifier,
    float? Value)
{
    /// <summary>True when this Sensor has the given hardware type, Sensor type and name.</summary>
    public bool Is(string hardwareType, string sensorType, string name) =>
        HardwareType == hardwareType && SensorType == sensorType && Name == name;
}

/// <summary>
/// A flat snapshot of every Sensor, plus what the library itself doesn't say: whether the PawnIO driver
/// is installed, which disk holds the system drive, and which network adapters are active.
/// </summary>
public sealed record SensorSnapshot(IReadOnlyList<Sensor> Sensors, bool PawnIoInstalled)
{
    /// <summary>The hardware identifier of the disk that holds the system drive (usually C:), or null if unknown.</summary>
    public string? SystemDisk { get; init; }

    /// <summary>
    /// The hardware identifiers of the physical network adapters that are up; empty when offline, null when
    /// they couldn't be found (the Sensor source logs why). The library also lists each adapter's
    /// filter-driver layers and virtual adapters, which never appear here.
    /// </summary>
    public IReadOnlySet<string>? ActiveNetworkAdapters { get; init; }
}

/// <summary>
/// The hardware boundary. Production reads LibreHardwareMonitorLib; tests use a scripted fake.
/// </summary>
public interface ISensorSource
{
    /// <summary>Refreshes the hardware and returns the current Sensors.</summary>
    SensorSnapshot Read();
}
