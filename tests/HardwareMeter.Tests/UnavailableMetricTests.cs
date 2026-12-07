namespace HardwareMeter.Tests;

public class UnavailableMetricTests
{
    [Fact]
    public void Without_PawnIO_temperature_shows_a_dash_with_the_reason()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        var temperature = app.CpuMetric("Temperature");
        Assert.Equal("—", temperature.ValueText);
        Assert.Equal("PawnIO driver not installed", temperature.UnavailableReason);
    }

    [Fact]
    public void A_Metric_with_no_matching_Sensor_shows_a_dash_with_no_sensor_found()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Remove("Cpu", "Load", "CPU Total");

        app.Clock.Tick();

        var usage = app.CpuMetric("Usage");
        Assert.Equal("—", usage.ValueText);
        Assert.Equal("No sensor found", usage.UnavailableReason);
    }

    [Fact]
    public void A_readable_Metric_has_no_reason()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        Assert.Null(app.CpuMetric("Temperature").UnavailableReason);
    }

    [Fact]
    public void After_PawnIO_is_installed_temperature_shows_values_on_the_next_tick()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());
        app.Clock.Tick();

        app.Sensors.PawnIoInstalled = true;
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 61f);
        app.Clock.Tick();

        var temperature = app.CpuMetric("Temperature");
        Assert.Equal("61 °C", temperature.ValueText);
        Assert.Null(temperature.UnavailableReason);
    }

    [Fact]
    public void When_a_Sensor_reappears_its_Metric_shows_values_on_the_next_tick()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var usage = app.Sensors.Get("Cpu", "Load", "CPU Total");
        app.Sensors.Remove("Cpu", "Load", "CPU Total");
        app.Clock.Tick();

        app.Sensors.Add(usage with { Value = 12.34f });
        app.Clock.Tick();

        Assert.Equal("12.3 %", app.CpuMetric("Usage").ValueText);
        Assert.Null(app.CpuMetric("Usage").UnavailableReason);
    }

    [Fact]
    public void The_view_is_notified_when_the_reason_changes()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());
        var temperature = app.CpuMetric("Temperature");
        var changed = new List<string?>();
        temperature.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Clock.Tick();

        Assert.Contains(nameof(temperature.UnavailableReason), changed);
    }

    [Fact]
    public void When_PawnIO_is_installed_but_temperature_has_no_value_it_shows_that_the_driver_failed_to_load()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", null);

        app.Clock.Tick();

        var temperature = app.CpuMetric("Temperature");
        Assert.Equal("—", temperature.ValueText);
        Assert.Equal("PawnIO driver failed to load", temperature.UnavailableReason);
    }

    [Fact]
    public void A_PawnIO_driver_that_fails_to_load_is_logged_once_while_it_stays_failed()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", null);

        app.Clock.Tick();
        app.Clock.Tick();
        app.Clock.Tick();

        var error = Assert.Single(app.ErrorLog.Errors);
        Assert.Contains("PawnIO driver failed to load", error.Message);
    }

    [Fact]
    public void A_Sensor_without_a_value_shows_a_dash_with_no_value_reported()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Load", "CPU Total", null);

        app.Clock.Tick();

        var usage = app.CpuMetric("Usage");
        Assert.Equal("—", usage.ValueText);
        Assert.Equal("Sensor reported no value", usage.UnavailableReason);
    }

    [Fact]
    public void When_the_Sensor_source_fails_every_Metric_shows_that_Sensors_could_not_be_read()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.FailNextRead();

        app.Clock.Tick();

        Assert.All(app.Dashboard.Cards.SelectMany(c => c.Metrics), m =>
        {
            Assert.Equal("—", m.ValueText);
            Assert.Equal("Could not read sensors", m.UnavailableReason);
        });
    }

    [Fact]
    public void A_failed_Sensor_read_is_logged_with_its_exception()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.FailNextRead();

        app.Clock.Tick();

        var error = Assert.Single(app.ErrorLog.Errors);
        Assert.IsType<InvalidOperationException>(error.Exception);
    }

    [Fact]
    public void Sensor_reads_that_keep_failing_are_logged_once_until_they_recover()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.FailNextRead();
        app.Clock.Tick();
        app.Sensors.FailNextRead();
        app.Clock.Tick();
        Assert.Single(app.ErrorLog.Errors);

        app.Clock.Tick();
        app.Sensors.FailNextRead();
        app.Clock.Tick();

        Assert.Equal(2, app.ErrorLog.Errors.Count);
    }

    [Fact]
    public void Normal_operation_logs_nothing()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();
        app.Clock.Tick();

        Assert.Empty(app.ErrorLog.Errors);
    }
}
