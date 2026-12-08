using System.Runtime.InteropServices;
using System.Windows.Interop;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.App;

/// <summary>
/// Global hotkeys through Win32 RegisterHotKey, received by a hidden message-only window on the UI thread. Windows
/// delivers them whichever app is in front, a borderless game included; the app runs elevated (ADR-0002), so an
/// elevated game doesn't block them either.
/// </summary>
internal sealed class Win32HotkeyRegistrar : IHotkeyRegistrar, IDisposable
{
    private const int HotkeyId = 1;
    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private static readonly IntPtr HwndMessage = new(-3);

    private readonly HwndSource _window;
    private bool _registered;

    public Win32HotkeyRegistrar()
    {
        _window = new HwndSource(new HwndSourceParameters("HardwareMeter hotkeys") { ParentWindow = HwndMessage });
        _window.AddHook(OnMessage);
    }

    public event EventHandler? Pressed;

    public bool TryRegister(Hotkey hotkey)
    {
        Unregister();
        // No repeat: holding the keys down toggles the Overlay once, not on and off over and over.
        _registered = RegisterHotKey(_window.Handle, HotkeyId, (uint)hotkey.Modifiers | ModNoRepeat, (uint)hotkey.VirtualKey);
        return _registered;
    }

    public void Unregister()
    {
        if (_registered)
            UnregisterHotKey(_window.Handle, HotkeyId);
        _registered = false;
    }

    public void Dispose()
    {
        Unregister();
        _window.RemoveHook(OnMessage);
        _window.Dispose();
    }

    private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam == HotkeyId)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
