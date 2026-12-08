using System.Windows;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;
using HardwareMeter.Sensors;

namespace HardwareMeter.App;

/// <summary>
/// Composition root: wires the real Sensor source and Clock to the Dashboard and the Tray icon. Closing the
/// Dashboard only hides it; Exit on the Tray icon's menu is the only way to quit.
/// </summary>
public partial class App : Application
{
    private LibreHardwareMonitorSensorSource? _sensors;
    private TimerClock? _clock;
    private TrayIcon? _trayIcon;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var log = new DailyFileLog(DailyFileLog.DefaultDirectory, () => DateTimeOffset.Now);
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
        _trayIcon = new TrayIcon(new TrayViewModel(monitoring), Dispatcher, OpenDashboard, Quit);

        MainWindow.Show();
        _clock.Start();
    }

    private void OpenDashboard()
    {
        MainWindow.Show();
        if (MainWindow.WindowState == WindowState.Minimized)
            MainWindow.WindowState = WindowState.Normal;
        MainWindow.Activate();
    }

    private void Quit()
    {
        _exiting = true;
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _clock?.Dispose();
        _sensors?.Dispose();
        base.OnExit(e);
    }
}
