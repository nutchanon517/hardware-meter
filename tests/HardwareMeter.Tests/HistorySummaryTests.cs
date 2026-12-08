namespace HardwareMeter.Tests;

public class HistorySummaryTests
{
    [Fact]
    public void Before_the_first_tick_min_average_and_max_show_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        var usage = app.CpuMetric("Usage");

        Assert.Equal(("—", "—", "—"), (usage.MinText, usage.AverageText, usage.MaxText));
    }

    [Fact]
    public void Min_average_and_max_cover_every_Reading_in_the_Recent_history()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        foreach (var value in new[] { 60f, 50f, 70f, 80f })
        {
            app.Sensors.Set("Cpu", "Temperature", "CPU Package", value);
            app.Clock.Tick();
        }

        var temperature = app.CpuMetric("Temperature");
        Assert.Equal(("50 °C", "65 °C", "80 °C"), (temperature.MinText, temperature.AverageText, temperature.MaxText));
    }

    [Fact]
    public void Readings_with_no_value_are_left_out_rather_than_counted_as_zero()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Sensors.Set("Cpu", "Load", "CPU Total", 40f);
        app.Clock.Tick();
        app.Sensors.FailNextRead();
        app.Clock.Tick();
        app.Sensors.Set("Cpu", "Load", "CPU Total", 60f);
        app.Clock.Tick();

        var usage = app.CpuMetric("Usage");
        Assert.Equal(("40.0 %", "50.0 %", "60.0 %"), (usage.MinText, usage.AverageText, usage.MaxText));
    }

    [Fact]
    public void A_Recent_history_of_only_gaps_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Sensors.FailNextRead();
        app.Clock.Tick();
        app.Sensors.FailNextRead();
        app.Clock.Tick();

        var usage = app.CpuMetric("Usage");
        Assert.Equal(("—", "—", "—"), (usage.MinText, usage.AverageText, usage.MaxText));
    }

    [Fact]
    public void Readings_older_than_the_Recent_history_no_longer_count()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 95f);
        app.Clock.Tick();
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 50f);
        for (var i = 0; i < 600; i++)
            app.Clock.Tick();

        Assert.Equal("50 °C", app.CpuMetric("Temperature").MaxText);
    }
}
