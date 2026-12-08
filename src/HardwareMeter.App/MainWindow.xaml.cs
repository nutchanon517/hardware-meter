using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.App;

/// <summary>
/// The Dashboard window. Its content size picks the Layout. It opens where it was left (or on the primary monitor
/// when that monitor is gone) and remembers its size and position when it is closed or the app exits.
/// </summary>
public partial class MainWindow : Window
{
    private IntPtr _handle;
    private PixelRect? _normalBounds;

    public MainWindow()
    {
        InitializeComponent();
        LocationChanged += (_, _) => TrackBounds();
        SizeChanged += (_, _) => TrackBounds();
    }

    private DashboardViewModel Dashboard => (DashboardViewModel)DataContext;

    /// <summary>Saves the window's last normal (not minimized or maximized) size and position, if it was ever shown.</summary>
    internal void RememberBounds()
    {
        if (_normalBounds is { } bounds)
            Dashboard.RememberBounds(bounds);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        UseDarkTitleBar();
        if (Dashboard.StartBounds() is { } bounds)
        {
            // Placed twice: moving onto a monitor with another DPI makes WPF rescale the window, and the second
            // call, now on that monitor, restores the exact size.
            for (var i = 0; i < 2; i++)
                SetWindowPos(_handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Width, bounds.Height, SwpNoZOrder | SwpNoActivate);
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        RememberBounds();
        base.OnClosing(e);
    }

    private void OnContentSizeChanged(object sender, SizeChangedEventArgs e) =>
        Dashboard.Resize(e.NewSize.Width, e.NewSize.Height);

    // In physical pixels, as Windows reports monitors. Checked through Win32 rather than WindowState, which is
    // updated only after the move to -32000 that minimizing makes.
    private void TrackBounds()
    {
        if (_handle == IntPtr.Zero || IsIconic(_handle) || IsZoomed(_handle) || !GetWindowRect(_handle, out var rect))
            return;
        _normalBounds = new PixelRect(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    // DWMWA_USE_IMMERSIVE_DARK_MODE, Windows 10 20H1 and later: matches the title bar to the dark theme.
    private const int UseImmersiveDarkMode = 20;

    private void UseDarkTitleBar()
    {
        var enabled = 1;
        // Cosmetic only: on failure the title bar stays light.
        _ = DwmSetWindowAttribute(_handle, UseImmersiveDarkMode, ref enabled, sizeof(int));
    }

    private const uint SwpNoZOrder = 0x4;
    private const uint SwpNoActivate = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);
}
