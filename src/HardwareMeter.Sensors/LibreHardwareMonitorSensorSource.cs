using HardwareMeter.Core.Logging;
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
    private readonly IErrorLog _log;
    private Computer _computer;
    private bool _pawnIoWhenOpened;
    private bool _pawnIoCheckFailing;

    public LibreHardwareMonitorSensorSource(IErrorLog log)
    {
        _log = log;
        _pawnIoWhenOpened = PawnIoInstalled();
        _computer = OpenComputer();
    }

    public SensorSnapshot Read()
    {
        var pawnIoInstalled = PawnIoInstalled();
        if (pawnIoInstalled && !_pawnIoWhenOpened)
        {
            // The library loads the driver when the Computer is opened, so a PawnIO installed while the app
            // runs is only used after reopening. This lets CPU temperatures appear without a restart.
            _computer.Close();
            _computer = OpenComputer();
            _pawnIoWhenOpened = true;
        }

        var sensors = new List<Sensor>();
        foreach (var hardware in _computer.Hardware)
            Collect(hardware, sensors);
        return new SensorSnapshot(sensors, pawnIoInstalled);
    }

    public void Dispose() => _computer.Close();

    private static Computer OpenComputer()
    {
        var computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsStorageEnabled = true,
            IsNetworkEnabled = true,
        };
        computer.Open();
        return computer;
    }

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

    // Treated as not installed when the check itself fails; logged once until it succeeds again.
    private bool PawnIoInstalled()
    {
        try
        {
            var installed = PawnIo.IsInstalled;
            _pawnIoCheckFailing = false;
            return installed;
        }
        catch (Exception e)
        {
            if (!_pawnIoCheckFailing)
                _log.Error("Checking whether the PawnIO driver is installed failed.", e);
            _pawnIoCheckFailing = true;
            return false;
        }
    }
}
