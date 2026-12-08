using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.Core.ViewModels;

/// <summary>
/// The global hotkey that toggles the Overlay. It follows the live settings, so a hotkey changed in Settings is
/// registered at once. When it can't be registered the Tray icon says so; the menu's toggle still works.
/// </summary>
public sealed class OverlayHotkey : IDisposable
{
    private readonly LiveSettings _settings;
    private readonly IHotkeyRegistrar _registrar;
    private readonly INotifications _notifications;
    private readonly IErrorLog _log;
    private readonly EventHandler _toggle;
    private string _requested;

    public OverlayHotkey(
        LiveSettings settings, OverlayViewModel overlay, IHotkeyRegistrar registrar, INotifications notifications,
        IErrorLog log)
    {
        _settings = settings;
        _registrar = registrar;
        _notifications = notifications;
        _log = log;
        _toggle = (_, _) => overlay.Toggle();
        _registrar.Pressed += _toggle;
        _settings.Changed += OnSettingsChanged;
        _requested = settings.Current.OverlayHotkey;
        Register(_requested);
    }

    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        _registrar.Pressed -= _toggle;
        _registrar.Unregister();
    }

    // Every change raises Changed; only a changed hotkey is registered again, even if the last one failed.
    // _requested is the hotkey last tried, registered or not.
    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        var hotkey = _settings.Current.OverlayHotkey;
        if (hotkey == _requested)
            return;
        _requested = hotkey;
        Register(hotkey);
    }

    private void Register(string text)
    {
        string problem;
        if (!Hotkey.TryParse(text, out var hotkey))
        {
            _registrar.Unregister();
            problem = Hotkey.Unusable(text);
        }
        else if (!_registrar.TryRegister(hotkey))
            problem = $"{hotkey} is already used by another app.";
        else
            return;

        _log.Error($"Couldn't register the Overlay hotkey {text}.");
        _notifications.Warn(
            "Overlay hotkey unavailable", $"{problem} Change it in Settings, or use Show Overlay on the Tray icon's menu.");
    }
}
