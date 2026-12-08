using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class OverlayTests
{
    private static string[] Labels(OverlayViewModel overlay) => overlay.Metrics.Select(m => m.Label).ToArray();

    private static string[] Values(OverlayViewModel overlay) => overlay.Metrics.Select(m => m.ValueText).ToArray();

    [Fact]
    public void The_Overlay_shows_CPU_and_GPU_temperature_and_usage_and_RAM_usage_in_that_order()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["CPU temp", "CPU usage", "GPU temp", "GPU usage", "RAM usage"], Labels(app.Overlay));
    }

    [Fact]
    public void Before_the_first_tick_every_Overlay_Metric_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.All(Values(app.Overlay), v => Assert.Equal("—", v));
    }

    [Fact]
    public void After_a_tick_the_Overlay_shows_the_current_Readings()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture: CPU 57 °C and 0.82 %; GPU 43.7 °C and 7 %; RAM 87.30 %.
        Assert.Equal(["57 °C", "0.8 %", "44 °C", "7 %", "87 %"], Values(app.Overlay));
    }

    [Fact]
    public void Without_PawnIO_the_CPU_temperature_on_the_Overlay_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        Assert.Equal("—", app.Overlay.Metrics[0].ValueText);
        Assert.Equal("1.7 %", app.Overlay.Metrics[1].ValueText);
    }

    [Fact]
    public void Each_tick_updates_the_Overlay_and_notifies_the_view()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        var changed = new List<string?>();
        app.Overlay.Metrics[3].PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Sensors.Set("GpuNvidia", "Load", "GPU Core", 99f);
        app.Clock.Tick();

        Assert.Equal("99 %", app.Overlay.Metrics[3].ValueText);
        Assert.Contains(nameof(OverlayMetricViewModel.ValueText), changed);
    }

    [Fact]
    public void By_default_the_Overlay_is_hidden_in_the_top_right_corner_of_the_primary_monitor()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.False(app.Overlay.IsVisible);
        Assert.Equal(OverlayCorner.TopRight, app.Overlay.Corner);
        Assert.Null(app.Overlay.Monitor);
    }

    [Fact]
    public void The_Overlay_starts_as_it_was_left()
    {
        var store = new InMemorySettingsStore(new AppSettings
        {
            OverlayVisible = true,
            OverlayCorner = OverlayCorner.BottomLeft,
            OverlayMonitor = @"\\.\DISPLAY2",
        });

        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.True(app.Overlay.IsVisible);
        Assert.Equal(OverlayCorner.BottomLeft, app.Overlay.Corner);
        Assert.Equal(@"\\.\DISPLAY2", app.Overlay.Monitor);
    }

    [Fact]
    public void Toggling_the_Overlay_shows_it_and_the_choice_survives_a_restart()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        var changed = new List<string?>();
        app.Overlay.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Overlay.Toggle();

        Assert.True(app.Overlay.IsVisible);
        Assert.Contains(nameof(OverlayViewModel.IsVisible), changed);
        Assert.True(TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store).Overlay.IsVisible);
    }

    [Fact]
    public void Toggling_a_shown_Overlay_hides_it_and_keeps_the_other_settings()
    {
        var store = new InMemorySettingsStore(new AppSettings { OverlayVisible = true, OverlayCorner = OverlayCorner.BottomRight });
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        app.Overlay.Toggle();

        Assert.False(app.Overlay.IsVisible);
        Assert.False(store.Load().OverlayVisible);
        Assert.Equal(OverlayCorner.BottomRight, store.Load().OverlayCorner);
    }

    [Fact]
    public void When_the_choice_cannot_be_saved_the_Overlay_still_toggles_for_this_session_and_the_error_is_logged()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        store.FailSave = true;

        app.Overlay.Toggle();

        Assert.True(app.Overlay.IsVisible);
        Assert.False(store.Load().OverlayVisible);
        Assert.Contains(app.ErrorLog.Errors, e => e.Exception is IOException);
    }

    [Fact]
    public void Changing_the_corner_in_Settings_moves_the_Overlay_immediately()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var settings = app.OpenSettings();
        var changed = new List<string?>();
        app.Overlay.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.OverlayCorner = OverlayCorner.BottomLeft;

        Assert.Equal(OverlayCorner.BottomLeft, app.Overlay.Corner);
        Assert.Contains(nameof(OverlayViewModel.Corner), changed);
    }

    [Fact]
    public void Changing_the_monitor_in_Settings_moves_the_Overlay_immediately()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var settings = app.OpenSettings();
        var changed = new List<string?>();
        app.Overlay.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.OverlayMonitor = settings.Monitors.Single(m => m.DeviceName == @"\\.\DISPLAY2");

        Assert.Equal(@"\\.\DISPLAY2", app.Overlay.Monitor);
        Assert.Contains(nameof(OverlayViewModel.Monitor), changed);
    }

    [Fact]
    public void Toggling_the_Overlay_while_Settings_is_open_is_not_undone_by_a_later_change_in_Settings()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        var settings = app.OpenSettings();

        app.Overlay.Toggle();
        settings.OverlayCorner = OverlayCorner.BottomLeft;

        Assert.True(app.Overlay.IsVisible);
        Assert.True(store.Load().OverlayVisible);
    }
}
