using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Sensors;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Core;

/// <summary>
/// The app wired together behind its seams: the Dashboard, the Tray icon, the Overlay and the Settings window all
/// read one Monitoring core and one copy of the live settings. The App passes the real adapters and the tests pass
/// fakes, so both run the same wiring. Starting the Clock and showing windows stay with the caller.
/// </summary>
public sealed class AppCore
{
    private readonly LiveSettings _settings;
    private readonly IStartupTask _startupTask;
    private readonly IErrorLog _log;
    private readonly IDisplays _displays;
    private OverlayHotkey? _overlayHotkey;

    public AppCore(
        ISensorSource sensors, IClock clock, ISettingsStore settingsStore, IErrorLog log, IStartupTask startupTask,
        IDisplays displays)
    {
        _startupTask = startupTask;
        _log = log;
        _displays = displays;
        var monitoring = new MonitoringCore(sensors, clock, log);
        // One copy of the settings, shared by the Dashboard, the Tray icon's menu, the Settings window and the Overlay.
        _settings = new LiveSettings(settingsStore);
        Dashboard = new DashboardViewModel(monitoring, _settings, log, displays);
        Tray = new TrayViewModel(monitoring, _settings);
        Overlay = new OverlayViewModel(monitoring, _settings, log);
    }

    public DashboardViewModel Dashboard { get; }

    public TrayViewModel Tray { get; }

    public OverlayViewModel Overlay { get; }

    /// <summary>A new Settings window's ViewModel on the live settings the Overlay follows; its monitor list is read now.</summary>
    public SettingsViewModel OpenSettings() => new(_settings, _startupTask, _log, _displays);

    /// <summary>
    /// Registers the global hotkey that toggles the Overlay. Call once, after the Tray icon that shows
    /// <paramref name="notifications"/> exists: a hotkey that can't be registered is reported at once. The caller
    /// disposes the result to release the hotkey.
    /// </summary>
    public OverlayHotkey StartOverlayHotkey(IHotkeyRegistrar registrar, INotifications notifications)
    {
        if (_overlayHotkey is not null)
            throw new InvalidOperationException("The Overlay hotkey has already been started.");
        return _overlayHotkey = new OverlayHotkey(_settings, Overlay, registrar, notifications, _log);
    }
}
