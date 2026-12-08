namespace HardwareMeter.Core.Settings;

/// <summary>Windows' global hotkeys, which work in every app, including a borderless game. Holds one hotkey at a time.</summary>
public interface IHotkeyRegistrar
{
    /// <summary>Raised on the UI thread when the registered hotkey is pressed.</summary>
    event EventHandler? Pressed;

    /// <summary>
    /// Releases the hotkey registered before, if any, and registers this one. False when Windows refuses, usually
    /// because another app already holds it; then no hotkey is registered.
    /// </summary>
    bool TryRegister(Hotkey hotkey);

    /// <summary>Releases the registered hotkey, if any.</summary>
    void Unregister();
}
