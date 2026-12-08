using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

/// <summary>Stands in for Windows' global hotkeys: one hotkey at a time, and some may be taken by other apps.</summary>
internal sealed class FakeHotkeyRegistrar : IHotkeyRegistrar
{
    /// <summary>Hotkeys another app already holds, so registering them fails.</summary>
    public HashSet<string> Taken { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The hotkey registered now, or <c>null</c>.</summary>
    public Hotkey? Registered { get; private set; }

    /// <summary>How many times a hotkey was registered, successfully or not.</summary>
    public int Registrations { get; private set; }

    public event EventHandler? Pressed;

    public bool TryRegister(Hotkey hotkey)
    {
        Registrations++;
        Registered = null;
        if (Taken.Contains(hotkey.ToString()))
            return false;
        Registered = hotkey;
        return true;
    }

    public void Unregister() => Registered = null;

    /// <summary>The user presses the registered hotkey, in any app.</summary>
    public void Press()
    {
        if (Registered is not null)
            Pressed?.Invoke(this, EventArgs.Empty);
    }
}
