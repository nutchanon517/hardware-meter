using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardCpuCardTests
{
    [Fact]
    public void Dashboard_has_a_CPU_card_with_usage_then_temperature()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        var card = Assert.Single(app.Dashboard.Cards);
        Assert.Equal("CPU", card.Title);
        Assert.Equal(["Usage", "Temperature"], card.Metrics.Select(m => m.Name));
    }

    [Fact]
    public void Before_the_first_tick_CPU_values_show_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal("—", app.CpuMetric("Usage").ValueText);
        Assert.Equal("—", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void After_a_tick_the_CPU_card_shows_usage_and_package_temperature_from_the_real_Sensors()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture: Cpu / Load / "CPU Total" = 0.82, Cpu / Temperature / "CPU Package" = 57.
        Assert.Equal("0.8 %", app.CpuMetric("Usage").ValueText);
        Assert.Equal("57 °C", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void Every_tick_shows_the_latest_Readings()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();

        app.Sensors.Set("Cpu", "Load", "CPU Total", 42.36f);
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 86f);
        app.Clock.Tick();

        Assert.Equal("42.4 %", app.CpuMetric("Usage").ValueText);
        Assert.Equal("86 °C", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void Readings_do_not_change_between_ticks()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();

        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 86f);

        Assert.Equal("57 °C", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void A_tick_notifies_the_view_that_the_value_changed()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var temperature = app.CpuMetric("Temperature");
        var changed = new List<string?>();
        temperature.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Clock.Tick();

        Assert.Contains(nameof(MetricViewModel.ValueText), changed);
    }

    [Fact]
    public void Without_PawnIO_usage_still_shows_but_temperature_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        // Fixture: "CPU Total" = 1.74, "CPU Package" temperature = null.
        Assert.Equal("1.7 %", app.CpuMetric("Usage").ValueText);
        Assert.Equal("—", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void Without_a_CPU_Package_Sensor_temperature_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Remove("Cpu", "Temperature", "CPU Package");

        app.Clock.Tick();

        Assert.Equal("—", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void When_the_Sensor_source_fails_CPU_values_show_a_dash_instead_of_stale_Readings()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();

        app.Sensors.FailNextRead();
        app.Clock.Tick();

        Assert.Equal("—", app.CpuMetric("Usage").ValueText);
        Assert.Equal("—", app.CpuMetric("Temperature").ValueText);
    }

    [Fact]
    public void After_a_failed_read_the_next_tick_shows_Readings_again()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.FailNextRead();
        app.Clock.Tick();

        app.Clock.Tick();

        Assert.Equal("57 °C", app.CpuMetric("Temperature").ValueText);
    }
}
