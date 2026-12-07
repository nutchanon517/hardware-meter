using System.Windows;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;
using HardwareMeter.Sensors;

namespace HardwareMeter.App;

/// <summary>Composition root: wires the real Sensor source and Clock to the Dashboard.</summary>
public partial class App : Application
{
    private LibreHardwareMonitorSensorSource? _sensors;
    private TimerClock? _clock;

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
        var dashboard = new DashboardViewModel(new MonitoringCore(_sensors, _clock, log));

        MainWindow = new MainWindow { DataContext = dashboard };
        MainWindow.Show();
        _clock.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _clock?.Dispose();
        _sensors?.Dispose();
        base.OnExit(e);
    }
}
