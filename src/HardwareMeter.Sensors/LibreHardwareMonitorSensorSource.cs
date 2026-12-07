using HardwareMeter.Core.Sensors;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;

namespace HardwareMeter.Sensors;

/// <summary>
/// Reads every Sensor through LibreHardwareMonitorLib. Kept thin: it only flattens what the library
/// reports; all mapping to Metrics lives in the Monitoring core.
/// </summary>
public sealed class LibreHardwareMonitorSensorSource : ISensorSource, IDisposable
{
    private readonly Computer _computer = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true,
        IsMemoryEnabled = true,
        IsStorageEnabled = true,
        IsNetworkEnabled = true,
    };

    public LibreHardwareMonitorSensorSource() => _computer.Open();

    public SensorSnapshot Read()
    {
        var sensors = new List<Sensor>();
        foreach (var hardware in _computer.Hardware)
            Collect(hardware, sensors);
        return new SensorSnapshot(sensors, PawnIoInstalled());
    }

    public void Dispose() => _computer.Close();

    private static void Collect(IHardware hardware, List<Sensor> into)
    {
        hardware.Update();
        foreach (var sensor in hardware.Sensors)
        {
            into.Add(new Sensor(
                hardware.HardwareType.ToString(),
                hardware.Name,
                sensor.SensorType.ToString(),
                sensor.Name,
                sensor.Identifier.ToString(),
                sensor.Value));
        }

        foreach (var sub in hardware.SubHardware)
            Collect(sub, into);
    }

    private static bool PawnIoInstalled()
    {
        try
        {
            return PawnIo.IsInstalled;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
