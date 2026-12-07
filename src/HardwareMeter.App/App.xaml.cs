using System.Windows;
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

        _sensors = new LibreHardwareMonitorSensorSource();
        _clock = new TimerClock();
        var dashboard = new DashboardViewModel(new MonitoringCore(_sensors, _clock));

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
