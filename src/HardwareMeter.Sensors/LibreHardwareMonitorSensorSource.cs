using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Sensors;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.Hardware.Storage;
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
    private bool _systemDiskLookupFailing;
    private bool _networkLookupFailing;
    private bool _memoryReadFailing;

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
        sensors.AddRange(PhysicalMemory());
        return new SensorSnapshot(sensors, pawnIoInstalled)
        {
            SystemDisk = SystemDisk(),
            ActiveNetworkAdapters = ActiveNetworkAdapters(),
        };
    }

    public void Dispose() => _computer.Close();

    private static Computer OpenComputer()
    {
        var computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            // Off: RAM is read from Windows (PhysicalMemory), as this group takes seconds to open when elevated.
            IsMemoryEnabled = false,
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
                hardware.Identifier.ToString(),
                sensor.SensorType.ToString(),
                sensor.Name,
                sensor.Identifier.ToString(),
                sensor.Value));
        }

        foreach (var sub in hardware.SubHardware)
            Collect(sub, into);
    }

    /// <summary>The identifier of the disk with a partition mounted as the Windows drive, usually C:.</summary>
    private string? SystemDisk()
    {
        try
        {
            var letter = char.ToUpperInvariant(Path.GetPathRoot(Environment.SystemDirectory)![0]);
            var disk = _computer.Hardware
                .OfType<StorageDevice>()
                .FirstOrDefault(d => d.Storage.Partitions?.Any(p => p.DriveLetter is { } l && char.ToUpperInvariant(l) == letter) == true);
            _systemDiskLookupFailing = false;
            return disk?.Identifier.ToString();
        }
        catch (Exception e)
        {
            if (!_systemDiskLookupFailing)
                _log.Error("Finding the disk that holds the system drive failed.", e);
            _systemDiskLookupFailing = true;
            return null;
        }
    }

    /// <summary>
    /// The hardware identifiers of the physical network adapters that are up. The library names each
    /// adapter "/nic/{escaped interface GUID}"; filter-driver layers and virtual adapters such as VPN tunnels
    /// and Hyper-V switches drop out, since their traffic also passes through a physical adapter.
    /// </summary>
    private IReadOnlySet<string>? ActiveNetworkAdapters()
    {
        try
        {
            var up = PhysicalNetworkAdapters.Up();
            _networkLookupFailing = false;
            return _computer.Hardware
                .Where(h => h.HardwareType == HardwareType.Network)
                .Select(h => h.Identifier.ToString())
                .Where(id => Guid.TryParse(Uri.UnescapeDataString(id).Split('/').Last(), out var guid) && up.Contains(guid))
                .ToHashSet();
        }
        catch (Exception e)
        {
            if (!_networkLookupFailing)
                _log.Error("Finding the active network adapters failed.", e);
            _networkLookupFailing = true;
            return null;
        }
    }

    // No RAM Sensors when the read fails, so RAM shows "—"; logged once until it succeeds again.
    private IEnumerable<Sensor> PhysicalMemory()
    {
        try
        {
            var memory = Sensors.PhysicalMemory.Read().ToArray();
            _memoryReadFailing = false;
            return memory;
        }
        catch (Exception e)
        {
            if (!_memoryReadFailing)
                _log.Error("Reading the physical memory's use failed.", e);
            _memoryReadFailing = true;
            return [];
        }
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
