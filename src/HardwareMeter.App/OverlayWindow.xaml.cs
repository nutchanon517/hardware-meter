using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;
using Microsoft.Win32;

namespace HardwareMeter.App;

/// <summary>
/// The Overlay window: always on top, click-through, never activated and kept out of Alt+Tab, pinned to a corner of
/// the chosen monitor. It follows the <see cref="OverlayViewModel"/>: shown or hidden, and moved when the corner,
/// the monitor, its size or the connected monitors change. Works over borderless and windowed games only.
/// </summary>
public partial class OverlayWindow : Window
{
    private const double MarginDips = 12;

    private readonly OverlayViewModel _overlay;
    private readonly IDisplays _displays;
    private readonly DispatcherTimer _keepOnTop;
    private IntPtr _handle;

    internal OverlayWindow(OverlayViewModel overlay, IDisplays displays)
    {
        InitializeComponent();
        _overlay = overlay;
        _displays = displays;
        DataContext = overlay;

        // A game that makes itself topmost can cover the Overlay; it is put back on top every second.
        _keepOnTop = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background,
            (_, _) => SetWindowPos(_handle, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate),
            Dispatcher);
        _keepOnTop.Stop();

        SizeChanged += (_, _) => Place();
        DpiChanged += (_, _) => Place();
        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
        _overlay.PropertyChanged += OnOverlayChanged;
    }

    /// <summary>Shows or hides the window to match the Overlay's visibility.</summary>
    internal void Follow()
    {
        if (_overlay.IsVisible)
        {
            // Shown see-through first, so it never flashes where Windows puts a new window before reaching its corner.
            Opacity = 0;
            Show();
            Place();
            Opacity = 1;
            _keepOnTop.Start();
        }
        else
        {
            _keepOnTop.Stop();
            Hide();
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        // Transparent to the mouse, never focused, and a tool window so it stays out of Alt+Tab.
        var style = GetWindowLongPtr(_handle, GwlExStyle);
        SetWindowLongPtr(_handle, GwlExStyle, style | WsExTransparent | WsExLayered | WsExToolWindow | WsExNoActivate);
    }

    protected override void OnClosed(EventArgs e)
    {
        _keepOnTop.Stop();
        SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        _overlay.PropertyChanged -= OnOverlayChanged;
        base.OnClosed(e);
    }

    private void OnOverlayChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OverlayViewModel.IsVisible))
            Dispatcher.BeginInvoke(Follow);
        else if (e.PropertyName is nameof(OverlayViewModel.Corner) or nameof(OverlayViewModel.Monitor))
            Dispatcher.BeginInvoke(Place);
    }

    // Raised on a system thread when a monitor is connected, removed or rearranged.
    private void OnDisplaysChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(Place);

    // Placed in physical pixels, as Windows reports monitors, so mixed-DPI setups land in the right corner.
    // Moving to a monitor with another DPI rescales the window, and SizeChanged places it again at its new size.
    private void Place()
    {
        if (_handle == IntPtr.Zero || !IsVisible)
            return;
        var displays = _displays.All();
        if (displays.Count == 0 || !GetWindowRect(_handle, out var rect))
            return;

        var display = OverlayPlacement.Choose(displays, _overlay.Monitor);
        var margin = (int)Math.Round(MarginDips * VisualTreeHelper.GetDpi(this).DpiScaleX);
        var (x, y) = OverlayPlacement.Position(
            display.WorkArea, _overlay.Corner, rect.Right - rect.Left, rect.Bottom - rect.Top, margin);
        SetWindowPos(_handle, HwndTopmost, x, y, 0, 0, SwpNoSize | SwpNoActivate);
    }

    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x20;
    private const long WsExToolWindow = 0x80;
    private const long WsExLayered = 0x80000;
    private const long WsExNoActivate = 0x8000000;
    private static readonly IntPtr HwndTopmost = new(-1);
    private const uint SwpNoSize = 0x1;
    private const uint SwpNoMove = 0x2;
    private const uint SwpNoActivate = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern long GetWindowLongPtr(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern long SetWindowLongPtr(IntPtr hWnd, int index, long value);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
}
