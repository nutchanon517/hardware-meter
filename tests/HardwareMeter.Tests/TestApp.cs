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
        Dashboard = new DashboardViewModel(new MonitoringCore(Sensors, Clock, ErrorLog));
    }

    public FakeSensorSource Sensors { get; }
    public ManualClock Clock { get; }
    public RecordingErrorLog ErrorLog { get; }
    public DashboardViewModel Dashboard { get; }

    public static TestApp Start(FakeSensorSource sensors) => new(sensors);

    public MetricViewModel CpuMetric(string name) => Metric("CPU", name);

    public MetricViewModel GpuMetric(string name) => Metric("GPU", name);

    private MetricViewModel Metric(string card, string name) =>
        Dashboard.Cards.Single(c => c.Title == card).Metrics.Single(m => m.Name == name);
}
