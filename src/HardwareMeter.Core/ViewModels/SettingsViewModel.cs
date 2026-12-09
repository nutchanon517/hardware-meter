using System.Globalization;
using System.Text.RegularExpressions;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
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
        Thresholds = Settings.Thresholds.Metrics.Select(m => new ThresholdViewModel(m, this)).ToArray();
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

    /// <summary>The Warm and Hot Thresholds of each Metric that has a Band, temperatures first.</summary>
    public IReadOnlyList<ThresholdViewModel> Thresholds { get; }

    /// <summary>Restores every Threshold to the spec's defaults. If that can't be saved nothing changes.</summary>
    public void ResetThresholds()
    {
        Save(s => s with { Thresholds = new Settings.Thresholds() }, "Thresholds");
        foreach (var row in Thresholds)
            row.Refresh();
    }

    /// <summary>The Thresholds a Metric has now.</summary>
    internal MetricThresholds ThresholdsOf(Metric metric) => _settings.Current.Thresholds.For(metric)!;

    /// <summary>
    /// Saves a Metric's new Thresholds and applies them at once, or, when they are invalid or can't be saved, keeps
    /// the old ones and says why in <see cref="Error"/>.
    /// </summary>
    internal void ChangeThresholds(Metric metric, string label, MetricThresholds thresholds)
    {
        if (Settings.Thresholds.Problem(metric, thresholds) is { } problem)
        {
            Error = $"{label}: {problem}";
            return;
        }
        Save(s => s with { Thresholds = s.Thresholds.With(metric, thresholds) }, $"{label} Thresholds");
    }

    /// <summary>Reports a Threshold that isn't a number.</summary>
    internal void RejectThreshold(string label) => Error = $"{label}: Enter a number.";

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

/// <summary>
/// One Metric's Thresholds in Settings: two number fields, Warm and Hot. A value that isn't a number, breaks
/// Warm &lt; Hot or is out of range is rejected: the field springs back and the Settings window's Error says why.
/// </summary>
public sealed class ThresholdViewModel : ObservableObject
{
    private readonly Metric _metric;
    private readonly SettingsViewModel _owner;

    internal ThresholdViewModel(Metric metric, SettingsViewModel owner)
    {
        _metric = metric;
        _owner = owner;
        Label = $"{MetricCatalogue.DisplayName(metric.Component)} {metric.DisplayName.ToLowerInvariant()}";
    }

    /// <summary>For example "CPU temperature" or "RAM usage".</summary>
    public string Label { get; }

    /// <summary>"°C" or "%".</summary>
    public string Unit => _metric.Unit;

    /// <summary>The Warm Threshold, for example "70".</summary>
    public string Warm
    {
        get => Text(_owner.ThresholdsOf(_metric).Warm);
        set
        {
            if (Number(value) is { } warm)
                _owner.ChangeThresholds(_metric, Label, _owner.ThresholdsOf(_metric) with { Warm = warm });
            OnPropertyChanged(nameof(Warm));
        }
    }

    /// <summary>The Hot Threshold, for example "85".</summary>
    public string Hot
    {
        get => Text(_owner.ThresholdsOf(_metric).Hot);
        set
        {
            if (Number(value) is { } hot)
                _owner.ChangeThresholds(_metric, Label, _owner.ThresholdsOf(_metric) with { Hot = hot });
            OnPropertyChanged(nameof(Hot));
        }
    }

    /// <summary>Tells the fields the Thresholds changed elsewhere, as Reset to defaults does.</summary>
    internal void Refresh()
    {
        OnPropertyChanged(nameof(Warm));
        OnPropertyChanged(nameof(Hot));
    }

    private double? Number(string? text)
    {
        // The user's own decimal separator, or a point.
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return value;
        _owner.RejectThreshold(Label);
        return null;
    }

    private static string Text(double value) => value.ToString("0.##", CultureInfo.CurrentCulture);
}
