using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class BandTests
{
    [Theory]
    [InlineData(69.9, Band.Normal)]
    [InlineData(70.0, Band.Warm)]
    [InlineData(70.1, Band.Warm)]
    [InlineData(84.9, Band.Warm)]
    [InlineData(85.0, Band.Hot)]
    [InlineData(85.1, Band.Hot)]
    public void A_Reading_is_Warm_or_Hot_from_exactly_its_Threshold_compared_unrounded(double value, Band band)
    {
        Assert.Equal(band, new MetricThresholds(70, 85).BandOf(value));
    }

    public static TheoryData<Metric> MetricsWithThresholds() => new(Thresholds.Metrics);

    [Theory]
    [MemberData(nameof(MetricsWithThresholds))]
    public void Each_Metric_s_default_Thresholds_bound_its_Bands_just_below_at_and_above(Metric metric)
    {
        var thresholds = new Thresholds().For(metric)!;

        Assert.Equal(Band.Normal, thresholds.BandOf(thresholds.Warm - 0.1));
        Assert.Equal(Band.Warm, thresholds.BandOf(thresholds.Warm));
        Assert.Equal(Band.Warm, thresholds.BandOf(thresholds.Warm + 0.1));
        Assert.Equal(Band.Warm, thresholds.BandOf(thresholds.Hot - 0.1));
        Assert.Equal(Band.Hot, thresholds.BandOf(thresholds.Hot));
        Assert.Equal(Band.Hot, thresholds.BandOf(thresholds.Hot + 0.1));
        Assert.Equal(Band.Unavailable, thresholds.BandOf(null));
    }

    [Fact]
    public void A_Reading_with_no_value_is_Unavailable()
    {
        Assert.Equal(Band.Unavailable, new MetricThresholds(70, 85).BandOf(null));
    }

    [Fact]
    public void The_defaults_are_the_ones_in_the_spec()
    {
        var thresholds = new Thresholds();

        Assert.Equal(new MetricThresholds(70, 85), thresholds.For(MetricCatalogue.CpuPackageTemperature));
        Assert.Equal(new MetricThresholds(70, 85), thresholds.For(MetricCatalogue.GpuCoreTemperature));
        Assert.Equal(new MetricThresholds(90, 100), thresholds.For(MetricCatalogue.GpuMemoryJunctionTemperature));
        Assert.Equal(new MetricThresholds(50, 60), thresholds.For(MetricCatalogue.DiskTemperature));
        Assert.Equal(new MetricThresholds(70, 90), thresholds.For(MetricCatalogue.CpuUsage));
        Assert.Equal(new MetricThresholds(70, 90), thresholds.For(MetricCatalogue.GpuUsage));
        Assert.Equal(new MetricThresholds(75, 90), thresholds.For(MetricCatalogue.RamUsage));
    }

    [Fact]
    public void Only_the_seven_temperatures_and_usage_percentages_have_Thresholds()
    {
        var withThresholds = MetricCatalogue.All.Where(m => new Thresholds().For(m) is not null);

        Assert.Equal(Thresholds.Metrics.OrderBy(m => m.DisplayName), withThresholds.OrderBy(m => m.DisplayName));
        Assert.Equal(7, Thresholds.Metrics.Count);
    }

    [Theory]
    [InlineData(70, 85, null)]
    [InlineData(0, 150, null)]
    [InlineData(85, 85, "Warm must be below Hot.")]
    [InlineData(90, 85, "Warm must be below Hot.")]
    [InlineData(-1, 85, "Thresholds must be between 0 and 150 °C.")]
    [InlineData(70, 150.5, "Thresholds must be between 0 and 150 °C.")]
    public void Temperature_Thresholds_must_be_ordered_and_within_0_to_150(double warm, double hot, string? problem)
    {
        Assert.Equal(problem, Thresholds.Problem(MetricCatalogue.CpuPackageTemperature, new MetricThresholds(warm, hot)));
    }

    [Theory]
    [InlineData(70, 100, null)]
    [InlineData(70, 101, "Thresholds must be between 0 and 100 %.")]
    [InlineData(-0.5, 90, "Thresholds must be between 0 and 100 %.")]
    public void Usage_Thresholds_must_be_within_0_to_100(double warm, double hot, string? problem)
    {
        Assert.Equal(problem, Thresholds.Problem(MetricCatalogue.RamUsage, new MetricThresholds(warm, hot)));
    }

    [Fact]
    public void Each_Metric_with_Thresholds_shows_its_Band_on_the_Dashboard()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 85f);
        app.Sensors.Set("Cpu", "Load", "CPU Total", 70f);

        app.Clock.Tick();

        Assert.Equal(Band.Hot, app.CpuMetric("Temperature").Band);
        Assert.Equal(Band.Warm, app.CpuMetric("Usage").Band);
        // Fixture: GPU 7 % and RAM 87.30 % against 75 / 90.
        Assert.Equal(Band.Normal, app.GpuMetric("Usage").Band);
        Assert.Equal(Band.Warm, app.RamMetric("Usage").Band);
    }

    [Fact]
    public void A_Metric_without_Thresholds_has_no_Band()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        Assert.Null(app.CpuMetric("Clock").Band);
        Assert.Null(app.RamMetric("Used").Band);
    }

    [Fact]
    public void A_Metric_with_Thresholds_but_no_value_is_Unavailable()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        Assert.Equal(Band.Unavailable, app.CpuMetric("Temperature").Band);
    }

    [Fact]
    public void Compact_and_Focus_show_the_same_Band_as_the_card()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 90f);
        app.Clock.Tick();

        app.Dashboard.Open(app.Card("CPU"));

        Assert.Equal(Band.Hot, app.Card("CPU").KeyMetrics.Single(m => m.Name == "Temperature").Band);
        Assert.Equal(Band.Hot, app.Dashboard.Focus!.Metrics.Single(m => m.Name == "Temperature").Band);
    }

    [Fact]
    public void The_Overlay_shows_the_same_Band_as_the_Dashboard()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 75f);

        app.Clock.Tick();

        Assert.Equal(Band.Warm, app.Overlay.Metrics.Single(m => m.Label == "CPU temp").Band);
        Assert.Equal(app.CpuMetric("Temperature").Band, app.Overlay.Metrics.Single(m => m.Label == "CPU temp").Band);
        // Fixture: RAM 87.30 %.
        Assert.Equal(Band.Warm, app.Overlay.Metrics.Single(m => m.Label == "RAM usage").Band);
    }

    [Fact]
    public void Changing_a_Threshold_recolours_the_values_at_once()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        var settings = app.OpenSettings();
        var cpuTemperature = settings.Thresholds.Single(t => t.Label == "CPU temperature");
        var changed = new List<string?>();
        app.CpuMetric("Temperature").PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        // Fixture: CPU package 57 °C.
        cpuTemperature.Warm = "50";
        settings.ApplyThresholds();

        Assert.Equal(Band.Warm, app.CpuMetric("Temperature").Band);
        Assert.Equal(Band.Warm, app.Overlay.Metrics.Single(m => m.Label == "CPU temp").Band);
        Assert.Equal(Band.Warm, app.Tray.Band);
        Assert.Contains(nameof(MetricViewModel.Band), changed);
    }
}
