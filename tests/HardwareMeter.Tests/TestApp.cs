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
        Dashboard = new DashboardViewModel(new MonitoringCore(Sensors, Clock));
    }

    public FakeSensorSource Sensors { get; }
    public ManualClock Clock { get; }
    public DashboardViewModel Dashboard { get; }

    public static TestApp Start(FakeSensorSource sensors) => new(sensors);

    public MetricViewModel CpuMetric(string name) =>
        Dashboard.Cards.Single(c => c.Title == "CPU").Metrics.Single(m => m.Name == name);
}
