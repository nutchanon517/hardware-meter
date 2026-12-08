using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class SettingsWindowTests
{
    private readonly InMemorySettingsStore _store = new();
    private readonly FakeStartupTask _task = new();
    private readonly RecordingErrorLog _log = new();

    private SettingsViewModel Open() => new(_store, _task, _log);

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
        var settings = new SettingsViewModel(store, _task, _log);

        settings.StartWithWindows = true;

        Assert.Equal(OverlayCorner.BottomRight, store.Load().OverlayCorner);
    }
}
