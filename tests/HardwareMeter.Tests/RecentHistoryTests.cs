using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class RecentHistoryTests
{
    [Fact]
    public void Before_the_first_tick_Recent_history_is_empty()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Empty(app.CpuMetric("Temperature").History);
    }

    [Fact]
    public void Each_tick_adds_one_Reading_to_every_Metric_s_Recent_history()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 86f);
        app.Clock.Tick();

        Assert.Equal([57, 86], app.CpuMetric("Temperature").History.Select(r => r.Value));
        Assert.All(AllMetrics(app), m => Assert.Equal(2, m.History.Count));
    }

    [Fact]
    public void After_601_ticks_every_Metric_holds_600_Readings_and_the_oldest_has_been_dropped()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();
        var firstTick = app.Clock.Now;
        for (var i = 0; i < 600; i++)
            app.Clock.Tick();

        Assert.All(AllMetrics(app), m =>
        {
            Assert.Equal(600, m.History.Count);
            Assert.Equal(firstTick.AddSeconds(1), m.History[0].At);
            Assert.Equal(app.Clock.Now, m.History[^1].At);
        });
    }

    [Fact]
    public void Ticks_where_a_Metric_was_unavailable_are_kept_as_gaps_not_zeros()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();

        var sensor = app.Sensors.Get("Cpu", "Temperature", "CPU Package");
        app.Sensors.Remove("Cpu", "Temperature", "CPU Package");
        app.Clock.Tick();
        app.Sensors.Add(sensor);
        app.Clock.Tick();

        Assert.Equal([57, null, 57], app.CpuMetric("Temperature").History.Select(r => r.Value));
    }

    [Fact]
    public void A_failed_Sensor_read_is_a_gap_in_every_Metric()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Sensors.FailNextRead();
        app.Clock.Tick();

        Assert.All(AllMetrics(app), m => Assert.Null(Assert.Single(m.History).Value));
    }

    [Fact]
    public void A_tick_notifies_the_view_that_the_history_changed()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var usage = app.CpuMetric("Usage");
        var changed = new List<string?>();
        usage.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Clock.Tick();

        Assert.Contains(nameof(MetricViewModel.History), changed);
    }

    [Fact]
    public void A_history_already_handed_to_the_view_does_not_change_on_later_ticks()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        var shown = app.CpuMetric("Usage").History;

        app.Clock.Tick();

        Assert.Single(shown);
    }

    private static IEnumerable<MetricViewModel> AllMetrics(TestApp app) =>
        app.Dashboard.Cards.SelectMany(c => c.Metrics);
}
