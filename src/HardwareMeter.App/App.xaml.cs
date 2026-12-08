using System.Windows;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;
using HardwareMeter.Sensors;

namespace HardwareMeter.App;

/// <summary>
/// Composition root: wires the real Sensor source, Clock and Settings store to the Dashboard, the Tray icon and
/// the Overlay. Closing the Dashboard only hides it; Exit on the Tray icon's menu is the only way to quit. Only one
/// copy runs: a second launch shows this copy's Dashboard and exits. Started at logon (<see cref="ScheduledStartupTask"/>), it
/// starts in the tray without the Dashboard. A global hotkey (<see cref="OverlayHotkey"/>) toggles the Overlay.
/// </summary>
public partial class App : Application
{
    private SingleInstance? _singleInstance;
    private LibreHardwareMonitorSensorSource? _sensors;
    private TimerClock? _clock;
    private TrayIcon? _trayIcon;
    private DailyFileLog? _log;
    private SettingsWindow? _settingsWindow;
    private LiveSettings? _settings;
    private OverlayWindow? _overlayWindow;
    private Win32HotkeyRegistrar? _hotkeys;
    private OverlayHotkey? _overlayHotkey;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var startedAtLogon = e.Args.Contains(ScheduledStartupTask.StartupArgument, StringComparer.OrdinalIgnoreCase);
        // Checked before the Sensor source opens, so a second launch never starts a second monitoring loop.
        // A copy started at logon while one already runs just exits rather than pop up the Dashboard.
        _singleInstance = SingleInstance.TryAcquire(signalRunningCopy: !startedAtLogon);
        if (_singleInstance is null)
        {
            Shutdown();
            return;
        }

        var log = _log = new DailyFileLog(DailyFileLog.DefaultDirectory, () => DateTimeOffset.Now);
        DispatcherUnhandledException += (_, args) => log.Error("Unhandled UI error.", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            log.Error("Unhandled error.", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) => log.Error("Unobserved task error.", args.Exception);

        _sensors = new LibreHardwareMonitorSensorSource(log);
        _clock = new TimerClock(log);
        var monitoring = new MonitoringCore(_sensors, _clock, log);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        // Windows signing out or shutting down closes the Dashboard for real rather than hiding it.
        SessionEnding += (_, _) => _exiting = true;
        MainWindow = new MainWindow { DataContext = new DashboardViewModel(monitoring) };
        MainWindow.Closing += (_, args) =>
        {
            if (_exiting)
                return;
            args.Cancel = true;
            MainWindow.Hide();
        };
        // One copy of the settings, shared by the Tray icon's menu, the Settings window and the Overlay.
        _settings = new LiveSettings(new JsonSettingsStore(JsonSettingsStore.DefaultPath, log));
        var overlay = new OverlayViewModel(monitoring, _settings, log);
        _overlayWindow = new OverlayWindow(overlay, new ScreenDisplays());
        _trayIcon = new TrayIcon(new TrayViewModel(monitoring), overlay, Dispatcher, OpenDashboard, OpenSettings, Quit);
        // After the Tray icon, which tells the user if the hotkey can't be registered.
        _hotkeys = new Win32HotkeyRegistrar();
        _overlayHotkey = new OverlayHotkey(_settings, overlay, _hotkeys, _trayIcon, log);
        // Another launch's request arrives on a thread-pool thread; the Dashboard is shown on the UI thread.
        _singleInstance.ListenForShowDashboard(() => Dispatcher.BeginInvoke(OpenDashboard));

        if (!startedAtLogon)
            MainWindow.Show();
        // Shown again if it was showing when the app last closed.
        _overlayWindow.Follow();
        _clock.Start();
    }

    private void OpenDashboard()
    {
        if (!_exiting)
            ShowInFront(MainWindow);
    }

    // One Settings window at a time; its monitor list is read each time it opens.
    private void OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow
            {
                DataContext = new SettingsViewModel(_settings!, new ScheduledStartupTask(), _log!, new ScreenDisplays()),
            };
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        ShowInFront(_settingsWindow);
    }

    private static void ShowInFront(Window window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;
        window.Activate();
    }

    private void Quit()
    {
        _exiting = true;
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _overlayHotkey?.Dispose();
        _hotkeys?.Dispose();
        _trayIcon?.Dispose();
        _overlayWindow?.Close();
        _clock?.Dispose();
        _sensors?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
