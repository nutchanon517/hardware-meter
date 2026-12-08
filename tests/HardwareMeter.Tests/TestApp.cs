using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

/// <summary>
/// The app wired as in production, except for the one seam: a fake Sensor source and a manual Clock.
/// </summary>
internal sealed class TestApp
{
    private TestApp(FakeSensorSource sensors)
    {
        Sensors = sensors;
        Clock = new ManualClock();
        ErrorLog = new RecordingErrorLog();
        var monitoring = new MonitoringCore(Sensors, Clock, ErrorLog);
        Dashboard = new DashboardViewModel(monitoring);
        Tray = new TrayViewModel(monitoring);
    }

    public FakeSensorSource Sensors { get; }
    public ManualClock Clock { get; }
    public RecordingErrorLog ErrorLog { get; }
    public DashboardViewModel Dashboard { get; }
    public TrayViewModel Tray { get; }

    public static TestApp Start(FakeSensorSource sensors) => new(sensors);

    public MetricViewModel CpuMetric(string name) => Metric("CPU", name);

    public MetricViewModel GpuMetric(string name) => Metric("GPU", name);

    public MetricViewModel RamMetric(string name) => Metric("RAM", name);

    public MetricViewModel DiskMetric(string name) => Metric("Disk", name);

    public MetricViewModel NetworkMetric(string name) => Metric("Network", name);

    public ComponentCardViewModel Card(string title) => Dashboard.Cards.Single(c => c.Title == title);

    private MetricViewModel Metric(string card, string name) =>
        Card(card).Metrics.Single(m => m.Name == name);
}
