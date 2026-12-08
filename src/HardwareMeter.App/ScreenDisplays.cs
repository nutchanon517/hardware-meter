using System.Runtime.InteropServices;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.App;

/// <summary>
/// The connected monitors as Windows reports them. The app is per-monitor DPI aware, so work areas are in
/// physical pixels. Read through Win32 rather than Windows Forms' Screen, which only the Tray icon uses (ADR-0005).
/// </summary>
internal sealed class ScreenDisplays : IDisplays
{
    public IReadOnlyList<Display> All()
    {
        var displays = new List<Display>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MonitorInfoEx { Size = Marshal.SizeOf<MonitorInfoEx>() };
            if (GetMonitorInfo(monitor, ref info))
            {
                var work = info.WorkArea;
                displays.Add(new Display(
                    info.DeviceName,
                    (info.Flags & MonitorInfoPrimary) != 0,
                    new PixelRect(work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top)));
            }
            return true;
        }, IntPtr.Zero);
        return displays;
    }

    private const uint MonitorInfoPrimary = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int Size;
        public Rect Monitor;
        public Rect WorkArea;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfoEx info);
}
