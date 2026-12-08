using System.ComponentModel;
using System.Runtime.InteropServices;
using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Sensors;

/// <summary>
/// The PC's physical memory as LibreHardwareMonitorLib's "Total Memory" ("/ram") reports it, read straight from
/// Windows. The library's Memory group isn't opened because, when elevated, it also probes every RAM module's SPD
/// chip over SMBus for temperatures, which takes about 4 seconds on each start and has no setting to skip it; the
/// app only needs the totals.
/// </summary>
internal static class PhysicalMemory
{
    private const string HardwareType = "Memory", HardwareName = "Total Memory", HardwareIdentifier = "/ram";
    private const double BytesPerGb = 1024d * 1024 * 1024;

    /// <summary>Memory Used and Memory Available in GB, and the Memory load in percent, with the library's identifiers.</summary>
    public static IEnumerable<Sensor> Read()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "GlobalMemoryStatusEx failed.");

        var used = (status.TotalPhys - status.AvailPhys) / BytesPerGb;
        var available = status.AvailPhys / BytesPerGb;
        yield return Sensor("Data", "Memory Used", "/ram/data/0", used);
        yield return Sensor("Data", "Memory Available", "/ram/data/1", available);
        yield return Sensor("Load", "Memory", "/ram/load/0", 100 * used / (used + available));
    }

    private static Sensor Sensor(string type, string name, string identifier, double value) =>
        new(HardwareType, HardwareName, HardwareIdentifier, type, name, identifier, (float)value);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx status);
}
