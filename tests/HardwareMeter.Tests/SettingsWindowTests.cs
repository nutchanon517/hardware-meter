using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class SettingsWindowTests
{
    private readonly InMemorySettingsStore _store = new();
    private readonly FakeStartupTask _task = new();
    private readonly RecordingErrorLog _log = new();

    private readonly FakeDisplays _displays = new();

    // A new LiveSettings each time, as the app has after a restart.
    private SettingsViewModel Open() => new(new LiveSettings(_store), _task, _log, _displays);

    [Fact]
    public void Start_with_Windows_is_off_by_default()
    {
        Assert.False(Open().StartWithWindows);
    }

    [Fact]
    public void Turning_on_Start_with_Windows_creates_the_logon_task_and_remembers_the_choice()
    {
        var settings = Open();

        settings.StartWithWindows = true;

        Assert.True(_task.Exists);
        Assert.True(Open().StartWithWindows);
    }

    [Fact]
    public void Turning_off_Start_with_Windows_removes_the_logon_task_and_remembers_the_choice()
    {
        var settings = Open();
        settings.StartWithWindows = true;

        settings.StartWithWindows = false;

        Assert.False(_task.Exists);
        Assert.False(Open().StartWithWindows);
    }

    [Fact]
    public void When_the_logon_task_cannot_be_created_the_option_stays_off_and_says_why()
    {
        var settings = Open();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _task.Fail = true;

        settings.StartWithWindows = true;

        Assert.False(settings.StartWithWindows);
        Assert.False(Open().StartWithWindows);
        Assert.Equal("Couldn't change Start with Windows. See the log for details.", settings.Error);
        Assert.Contains(nameof(SettingsViewModel.StartWithWindows), changed);
        Assert.Contains(_log.Errors, e => e.Exception is InvalidOperationException);
    }

    [Fact]
    public void When_the_choice_cannot_be_saved_the_logon_task_is_not_left_behind()
    {
        var settings = Open();
        _store.FailSave = true;

        settings.StartWithWindows = true;

        Assert.False(_task.Exists);
        Assert.False(settings.StartWithWindows);
        Assert.NotNull(settings.Error);
    }

    [Fact]
    public void A_later_successful_change_clears_the_error()
    {
        var settings = Open();
        _task.Fail = true;
        settings.StartWithWindows = true;

        _task.Fail = false;
        settings.StartWithWindows = true;

        Assert.True(settings.StartWithWindows);
        Assert.Null(settings.Error);
    }

    [Fact]
    public void Changing_Start_with_Windows_keeps_the_other_settings()
    {
        var store = new InMemorySettingsStore(new AppSettings { OverlayCorner = OverlayCorner.BottomRight });
        var settings = new SettingsViewModel(new LiveSettings(store), _task, _log, _displays);

        settings.StartWithWindows = true;

        Assert.Equal(OverlayCorner.BottomRight, store.Load().OverlayCorner);
    }

    [Fact]
    public void The_four_corners_are_offered_and_top_right_is_chosen_by_default()
    {
        var settings = Open();

        Assert.Equal(
            ["Top left", "Top right", "Bottom left", "Bottom right"],
            settings.Corners.Select(c => c.Label));
        Assert.Equal(OverlayCorner.TopRight, settings.OverlayCorner);
    }

    [Fact]
    public void A_changed_corner_is_remembered()
    {
        Open().OverlayCorner = OverlayCorner.BottomLeft;

        Assert.Equal(OverlayCorner.BottomLeft, Open().OverlayCorner);
    }

    [Fact]
    public void When_the_corner_cannot_be_saved_it_springs_back_and_says_why()
    {
        var settings = Open();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _store.FailSave = true;

        settings.OverlayCorner = OverlayCorner.BottomLeft;

        Assert.Equal(OverlayCorner.TopRight, settings.OverlayCorner);
        Assert.Equal("Couldn't save the Overlay corner. See the log for details.", settings.Error);
        Assert.Contains(nameof(SettingsViewModel.OverlayCorner), changed);
    }

    [Fact]
    public void The_primary_monitor_is_offered_first_and_chosen_by_default_then_each_connected_monitor()
    {
        var settings = Open();

        Assert.Equal(
            ["Primary monitor", "Display 1 (primary)", "Display 2"],
            settings.Monitors.Select(m => m.Label));
        Assert.Null(settings.OverlayMonitor.DeviceName);
    }

    [Fact]
    public void A_chosen_monitor_is_remembered()
    {
        var settings = Open();

        settings.OverlayMonitor = settings.Monitors.Single(m => m.Label == "Display 2");

        Assert.Equal(@"\\.\DISPLAY2", Open().OverlayMonitor.DeviceName);
        Assert.Equal(@"\\.\DISPLAY2", _store.Load().OverlayMonitor);
    }

    [Fact]
    public void A_chosen_monitor_that_is_disconnected_is_still_shown_as_the_choice()
    {
        _store.Save(new AppSettings { OverlayMonitor = @"\\.\DISPLAY3" });

        var settings = Open();

        Assert.Equal("Display 3 (not connected)", settings.OverlayMonitor.Label);
        Assert.Contains(settings.OverlayMonitor, settings.Monitors);
    }

    [Fact]
    public void The_Overlay_hotkey_is_Ctrl_Shift_O_by_default()
    {
        Assert.Equal("Ctrl+Shift+O", Open().OverlayHotkey);
    }

    [Fact]
    public void A_changed_hotkey_is_remembered_as_written_in_one_way()
    {
        Open().OverlayHotkey = "alt + ctrl + h";

        Assert.Equal("Ctrl+Alt+H", Open().OverlayHotkey);
        Assert.Equal("Ctrl+Alt+H", _store.Load().OverlayHotkey);
    }

    [Fact]
    public void A_hotkey_that_cannot_be_used_is_not_saved_springs_back_and_says_why()
    {
        var settings = Open();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.OverlayHotkey = "Shift+O";

        Assert.Equal("Ctrl+Shift+O", settings.OverlayHotkey);
        Assert.Equal("Ctrl+Shift+O", _store.Load().OverlayHotkey);
        Assert.Equal(
            "\"Shift+O\" can't be a hotkey. Hold Ctrl, Alt or Win with a letter, digit, F-key or navigation key.",
            settings.Error);
        Assert.Contains(nameof(SettingsViewModel.OverlayHotkey), changed);
    }

    [Fact]
    public void When_the_hotkey_cannot_be_saved_it_springs_back_and_says_why()
    {
        var settings = Open();
        _store.FailSave = true;

        settings.OverlayHotkey = "Ctrl+Alt+H";

        Assert.Equal("Ctrl+Shift+O", settings.OverlayHotkey);
        Assert.Equal("Couldn't save the Overlay hotkey. See the log for details.", settings.Error);
    }

    [Fact]
    public void When_the_monitor_cannot_be_saved_it_springs_back_and_says_why()
    {
        var settings = Open();
        _store.FailSave = true;

        settings.OverlayMonitor = settings.Monitors.Single(m => m.Label == "Display 2");

        Assert.Null(settings.OverlayMonitor.DeviceName);
        Assert.Equal("Couldn't save the Overlay monitor. See the log for details.", settings.Error);
    }
}
