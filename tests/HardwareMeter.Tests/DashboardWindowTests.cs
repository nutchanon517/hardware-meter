using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

public class DashboardWindowTests
{
    [Fact]
    public void A_first_run_has_no_remembered_bounds_so_the_window_opens_at_its_default_size()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Null(app.Dashboard.StartBounds());
    }

    [Fact]
    public void The_window_s_size_and_position_are_remembered_after_a_restart()
    {
        var store = new InMemorySettingsStore();
        var first = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        first.Dashboard.RememberBounds(new PixelRect(2200, 300, 1200, 700));

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Equal(new PixelRect(2200, 300, 1200, 700), restarted.Dashboard.StartBounds());
    }

    [Fact]
    public void A_window_left_on_a_monitor_that_is_no_longer_connected_opens_centred_on_the_primary_monitor()
    {
        var store = new InMemorySettingsStore();
        TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store).Dashboard.RememberBounds(new PixelRect(2200, 300, 1000, 300));

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        restarted.Displays.Connected.RemoveAt(1);

        // The primary monitor's work area is 1920 × 1040 at (0, 0).
        Assert.Equal(new PixelRect(460, 370, 1000, 300), restarted.Dashboard.StartBounds());
    }

    [Fact]
    public void A_window_too_big_for_the_primary_monitor_is_shrunk_to_fit_it()
    {
        var store = new InMemorySettingsStore();
        TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store).Dashboard.RememberBounds(new PixelRect(2000, 0, 2500, 1400));

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        restarted.Displays.Connected.RemoveAt(1);

        Assert.Equal(new PixelRect(0, 0, 1920, 1040), restarted.Dashboard.StartBounds());
    }

    [Fact]
    public void A_window_partly_off_its_monitor_stays_where_it_was_left()
    {
        var store = new InMemorySettingsStore();
        TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store).Dashboard.RememberBounds(new PixelRect(-200, 900, 960, 312));

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Equal(new PixelRect(-200, 900, 960, 312), restarted.Dashboard.StartBounds());
    }

    [Fact]
    public void When_the_bounds_cannot_be_saved_the_error_is_logged()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        store.FailSave = true;

        app.Dashboard.RememberBounds(new PixelRect(100, 100, 960, 312));

        Assert.Null(store.Load().DashboardBounds);
        Assert.Contains(app.ErrorLog.Errors, e => e.Exception is IOException);
    }
}
