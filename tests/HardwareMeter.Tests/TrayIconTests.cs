using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class TrayIconTests
{
    [Fact]
    public void Before_the_first_tick_the_Tray_icon_shows_a_neutral_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal("—", app.Tray.TemperatureText);
        Assert.Equal(TemperatureBand.Unavailable, app.Tray.Band);
    }

    [Fact]
    public void After_a_tick_the_Tray_icon_shows_the_CPU_package_temperature_as_a_whole_number()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture: Cpu / Temperature / "CPU Package" = 57.
        Assert.Equal("57", app.Tray.TemperatureText);
        Assert.Equal(TemperatureBand.Normal, app.Tray.Band);
    }

    [Theory]
    [InlineData(40f, TemperatureBand.Normal)]
    [InlineData(69.9f, TemperatureBand.Normal)]
    [InlineData(70f, TemperatureBand.Warm)]
    [InlineData(85f, TemperatureBand.Warm)]
    [InlineData(85.1f, TemperatureBand.Hot)]
    [InlineData(101f, TemperatureBand.Hot)]
    public void The_colour_band_follows_the_temperature_at_the_boundaries(float celsius, TemperatureBand band)
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", celsius);

        app.Clock.Tick();

        Assert.Equal(band, app.Tray.Band);
    }

    [Fact]
    public void Each_tick_updates_the_temperature_and_notifies_the_view()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        var changed = new List<string?>();
        app.Tray.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 86f);
        app.Clock.Tick();

        Assert.Equal("86", app.Tray.TemperatureText);
        Assert.Equal(TemperatureBand.Hot, app.Tray.Band);
        Assert.Contains(nameof(TrayViewModel.TemperatureText), changed);
        Assert.Contains(nameof(TrayViewModel.Band), changed);
        Assert.Contains(nameof(TrayViewModel.Tooltip), changed);
    }

    [Fact]
    public void Without_PawnIO_the_Tray_icon_shows_a_neutral_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        Assert.Equal("—", app.Tray.TemperatureText);
        Assert.Equal(TemperatureBand.Unavailable, app.Tray.Band);
    }

    [Fact]
    public void When_the_Sensor_source_fails_the_Tray_icon_shows_a_neutral_dash_instead_of_a_stale_temperature()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();

        app.Sensors.FailNextRead();
        app.Clock.Tick();

        Assert.Equal("—", app.Tray.TemperatureText);
        Assert.Equal(TemperatureBand.Unavailable, app.Tray.Band);
    }

    [Fact]
    public void The_tooltip_summarises_CPU_GPU_and_RAM()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture: CPU 0.82 % and 57 °C; GPU 7 % and 43.7 °C; RAM 87.30 %.
        Assert.Equal(
            "Hardware Meter\nCPU 0.8 % · 57 °C\nGPU 7 % · 44 °C\nRAM 87 %",
            app.Tray.Tooltip);
    }

    [Fact]
    public void The_tooltip_shows_a_dash_for_each_Metric_that_cannot_be_read()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        Assert.Contains("CPU 1.7 % · —", app.Tray.Tooltip);
    }

    [Fact]
    public void The_tooltip_fits_the_128_character_limit_of_the_Windows_notification_area()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Load", "CPU Total", 100f);
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 105f);
        app.Sensors.Set("GpuNvidia", "Load", "GPU Core", 100f);
        app.Sensors.Set("GpuNvidia", "Temperature", "GPU Core", 105f);
        app.Sensors.SetOn("Total Memory", "Load", "Memory", 100f);

        app.Clock.Tick();

        Assert.True(app.Tray.Tooltip.Length < 128, app.Tray.Tooltip);
    }
}
