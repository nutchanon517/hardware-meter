using System.Text.RegularExpressions;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.Core.ViewModels;

/// <summary>A screen corner as offered in Settings.</summary>
public sealed record CornerOption(OverlayCorner Value, string Label);

/// <summary>A monitor as offered in Settings: <c>null</c> stands for whichever monitor is primary.</summary>
public sealed record MonitorOption(string? DeviceName, string Label);

/// <summary>
/// The Settings window: each option is saved as soon as it changes, into the live settings the rest of the
/// app follows, so an Overlay change applies at once.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly LiveSettings _settings;
    private readonly IStartupTask _startupTask;
    private readonly IErrorLog _log;
    private string? _error;

    public SettingsViewModel(LiveSettings settings, IStartupTask startupTask, IErrorLog log, IDisplays displays)
    {
        _settings = settings;
        _startupTask = startupTask;
        _log = log;
        Monitors = MonitorOptions(displays.All(), settings.Current.OverlayMonitor);
    }

    /// <summary>The four corners the Overlay can be pinned to, in reading order.</summary>
    public IReadOnlyList<CornerOption> Corners { get; } =
    [
        new(Settings.OverlayCorner.TopLeft, "Top left"),
        new(Settings.OverlayCorner.TopRight, "Top right"),
        new(Settings.OverlayCorner.BottomLeft, "Bottom left"),
        new(Settings.OverlayCorner.BottomRight, "Bottom right"),
    ];

    /// <summary>
    /// The primary monitor, then each connected monitor, then the chosen one if it isn't connected, so the
    /// choice still shows.
    /// </summary>
    public IReadOnlyList<MonitorOption> Monitors { get; }

    /// <summary>
    /// Whether the app starts in the tray at logon. Changing it creates or removes the logon task; if that
    /// fails the option keeps its previous value and <see cref="Error"/> says so.
    /// </summary>
    public bool StartWithWindows
    {
        get => _settings.Current.StartWithWindows;
        set
        {
            var previous = _settings.Current.StartWithWindows;
            try
            {
                SetStartupTask(value);
                try
                {
                    _settings.Change(s => s with { StartWithWindows = value });
                }
                catch
                {
                    // The task follows the saved choice: undo it, so the two don't disagree.
                    TryUndo(previous);
                    throw;
                }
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

    /// <summary>The Overlay's corner. If it can't be saved it keeps its previous value and <see cref="Error"/> says so.</summary>
    public OverlayCorner OverlayCorner
    {
        get => _settings.Current.OverlayCorner;
        set
        {
            Save(s => s with { OverlayCorner = value }, "Overlay corner");
            OnPropertyChanged(nameof(OverlayCorner));
        }
    }

    /// <summary>The Overlay's monitor, one of <see cref="Monitors"/>. If it can't be saved it keeps its previous value.</summary>
    public MonitorOption OverlayMonitor
    {
        get => Monitors.FirstOrDefault(m => SameMonitor(m.DeviceName, _settings.Current.OverlayMonitor)) ?? Monitors[0];
        set
        {
            // A combo box sets null while its items are replaced; that is not a choice.
            if (value is not null)
                Save(s => s with { OverlayMonitor = value.DeviceName }, "Overlay monitor");
            OnPropertyChanged(nameof(OverlayMonitor));
        }
    }

    /// <summary>
    /// The hotkey that toggles the Overlay, such as "Ctrl+Shift+O", saved in one spelling and registered at once.
    /// One that can't be a hotkey, or can't be saved, keeps the previous value and <see cref="Error"/> says why.
    /// </summary>
    public string OverlayHotkey
    {
        get => _settings.Current.OverlayHotkey;
        set
        {
            if (Hotkey.TryParse(value, out var hotkey))
                Save(s => s with { OverlayHotkey = hotkey.ToString() }, "Overlay hotkey");
            else
                Error = Hotkey.Unusable(value);
            OnPropertyChanged(nameof(OverlayHotkey));
        }
    }

    /// <summary>Why the last change didn't take effect, or <c>null</c>.</summary>
    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }

    private void Save(Func<AppSettings, AppSettings> change, string what)
    {
        try
        {
            _settings.Change(change);
            Error = null;
        }
        catch (Exception e)
        {
            _log.Error($"Couldn't save the {what}.", e);
            Error = $"Couldn't save the {what}. See the log for details.";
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

    private static MonitorOption[] MonitorOptions(IReadOnlyList<Display> displays, string? chosen)
    {
        var options = new List<MonitorOption> { new(null, "Primary monitor") };
        options.AddRange(displays.Select(d => new MonitorOption(d.DeviceName, Name(d.DeviceName) + (d.IsPrimary ? " (primary)" : ""))));
        if (chosen is not null && !options.Any(o => SameMonitor(o.DeviceName, chosen)))
            options.Add(new MonitorOption(chosen, Name(chosen) + " (not connected)"));
        return [.. options];
    }

    // Windows doesn't promise the case of a device name; compared as OverlayPlacement.Choose does.
    private static bool SameMonitor(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // \\.\DISPLAY2 reads "Display 2", as Windows numbers it; any other name is shown as it is.
    private static string Name(string deviceName) =>
        DisplayNumber().Match(deviceName) is { Success: true } m ? $"Display {m.Groups[1].Value}" : deviceName;

    [GeneratedRegex(@"^\\\\\.\\DISPLAY(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex DisplayNumber();
}
