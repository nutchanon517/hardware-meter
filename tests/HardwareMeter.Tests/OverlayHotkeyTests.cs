using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class OverlayHotkeyTests
{
    [Fact]
    public void Ctrl_Shift_O_is_registered_by_default()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal("Ctrl+Shift+O", app.Hotkeys.Registered?.ToString());
        Assert.Empty(app.Notifications.Shown);
    }

    [Fact]
    public void Pressing_the_hotkey_shows_the_Overlay_and_pressing_it_again_hides_it()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Hotkeys.Press();
        Assert.True(app.Overlay.IsVisible);

        app.Hotkeys.Press();
        Assert.False(app.Overlay.IsVisible);
    }

    [Fact]
    public void A_saved_hotkey_is_registered_at_startup()
    {
        var store = new InMemorySettingsStore(new AppSettings { OverlayHotkey = "Alt+F10" });

        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Equal("Alt+F10", app.Hotkeys.Registered?.ToString());
    }

    [Fact]
    public void Changing_the_hotkey_in_Settings_registers_it_immediately_and_it_survives_a_restart()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        var settings = app.OpenSettings();

        settings.OverlayHotkey = "Ctrl+Alt+H";

        Assert.Equal("Ctrl+Alt+H", app.Hotkeys.Registered?.ToString());
        Assert.Equal("Ctrl+Alt+H", store.Load().OverlayHotkey);
        Assert.Equal("Ctrl+Alt+H", TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store).Hotkeys.Registered?.ToString());
        app.Hotkeys.Press();
        Assert.True(app.Overlay.IsVisible);
    }

    [Fact]
    public void Changing_another_setting_does_not_register_the_hotkey_again()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var settings = app.OpenSettings();

        settings.OverlayCorner = OverlayCorner.BottomLeft;
        app.Overlay.Toggle();

        Assert.Equal(1, app.Hotkeys.Registrations);
    }

    [Fact]
    public void When_the_hotkey_is_taken_at_startup_the_Tray_icon_says_so_and_the_menu_still_toggles_the_Overlay()
    {
        var hotkeys = new FakeHotkeyRegistrar { Taken = { "Ctrl+Shift+O" } };

        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), hotkeys: hotkeys);

        var (title, text) = Assert.Single(app.Notifications.Shown);
        Assert.Equal("Overlay hotkey unavailable", title);
        Assert.Equal(
            "Ctrl+Shift+O is already used by another app. Change it in Settings, or use Show Overlay on the Tray icon's menu.",
            text);
        Assert.Contains(app.ErrorLog.Errors, e => e.Message.Contains("Ctrl+Shift+O"));
        app.Overlay.Toggle();
        Assert.True(app.Overlay.IsVisible);
    }

    [Fact]
    public void When_a_hotkey_chosen_in_Settings_is_taken_the_Tray_icon_says_so_and_the_old_one_is_released()
    {
        var hotkeys = new FakeHotkeyRegistrar { Taken = { "Ctrl+Alt+H" } };
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store, hotkeys);
        var settings = app.OpenSettings();

        settings.OverlayHotkey = "Ctrl+Alt+H";

        Assert.Null(app.Hotkeys.Registered);
        Assert.Equal("Ctrl+Alt+H", store.Load().OverlayHotkey);
        Assert.Contains("Ctrl+Alt+H", Assert.Single(app.Notifications.Shown).Text);
    }

    [Fact]
    public void Choosing_a_free_hotkey_after_a_taken_one_works_without_another_notification()
    {
        var hotkeys = new FakeHotkeyRegistrar { Taken = { "Ctrl+Shift+O" } };
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), hotkeys: hotkeys);
        var settings = app.OpenSettings();

        settings.OverlayHotkey = "Ctrl+Alt+H";

        Assert.Equal("Ctrl+Alt+H", app.Hotkeys.Registered?.ToString());
        Assert.Single(app.Notifications.Shown);
    }

    [Fact]
    public void An_unreadable_hotkey_in_the_settings_file_is_reported_through_the_Tray_icon()
    {
        var store = new InMemorySettingsStore(new AppSettings { OverlayHotkey = "Banana" });

        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Null(app.Hotkeys.Registered);
        Assert.Equal(
            "\"Banana\" can't be a hotkey. Hold Ctrl, Alt or Win with a letter, digit, F-key or navigation key. "
            + "Change it in Settings, or use Show Overlay on the Tray icon's menu.",
            Assert.Single(app.Notifications.Shown).Text);
    }

    [Fact]
    public void The_hotkey_is_released_when_the_app_closes()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.OverlayHotkey.Dispose();

        Assert.Null(app.Hotkeys.Registered);
    }
}
