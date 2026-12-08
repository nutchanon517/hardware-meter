using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.Core.ViewModels;

/// <summary>The Settings window: each option is saved as soon as it changes.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore _store;
    private readonly IStartupTask _startupTask;
    private readonly IErrorLog _log;
    private AppSettings _settings;
    private string? _error;

    public SettingsViewModel(ISettingsStore store, IStartupTask startupTask, IErrorLog log)
    {
        _store = store;
        _startupTask = startupTask;
        _log = log;
        _settings = store.Load();
    }

    /// <summary>
    /// Whether the app starts in the tray at logon. Changing it creates or removes the logon task; if that
    /// fails the option keeps its previous value and <see cref="Error"/> says so.
    /// </summary>
    public bool StartWithWindows
    {
        get => _settings.StartWithWindows;
        set
        {
            var previous = _settings.StartWithWindows;
            try
            {
                SetStartupTask(value);
                try
                {
                    _store.Save(_settings with { StartWithWindows = value });
                }
                catch
                {
                    // The task follows the saved choice: undo it, so the two don't disagree.
                    TryUndo(previous);
                    throw;
                }
                _settings = _settings with { StartWithWindows = value };
                Error = null;
            }
            catch (Exception e)
            {
                _log.Error($"Couldn't turn Start with Windows {(value ? "on" : "off")}.", e);
                Error = "Couldn't change Start with Windows. See the log for details.";
            }
            // Also raised on failure, so a checkbox the user just ticked springs back.
            OnPropertyChanged(nameof(StartWithWindows));
        }
    }

    private void SetStartupTask(bool on)
    {
        if (on)
            _startupTask.Create();
        else
            _startupTask.Remove();
    }

    private void TryUndo(bool previous)
    {
        try
        {
            SetStartupTask(previous);
        }
        catch (Exception e)
        {
            _log.Error("Couldn't undo the Start with Windows task after the setting failed to save.", e);
        }
    }

    /// <summary>Why the last change didn't take effect, or <c>null</c>.</summary>
    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }
}
