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
        Thresholds = Settings.Thresholds.Metrics
            .Select(m => new ThresholdViewModel(m, settings.Current.Thresholds.For(m)!))
            .ToArray();
        foreach (var row in Thresholds)
        {
            row.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ThresholdViewModel.IsChanged))
                    OnPropertyChanged(nameof(HasUnappliedThresholds));
            };
        }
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

    /// <summary>
    /// The Warm and Hot Thresholds of each Metric that has a Band, temperatures first. Edits are drafts until
    /// <see cref="ApplyThresholds"/>.
    /// </summary>
    public IReadOnlyList<ThresholdViewModel> Thresholds { get; }

    /// <summary>Whether any Threshold field has been edited since the Thresholds were last applied.</summary>
    public bool HasUnappliedThresholds => Thresholds.Any(t => t.IsChanged);

    /// <summary>
    /// Saves every Threshold field and applies them at once, while Settings stays open. All are checked first: if
    /// any isn't a number, is out of range or has Warm not below Hot, nothing is saved, the drafts stay as typed and
    /// <see cref="Error"/> says which Metric and why. If they can't be saved they stay unapplied.
    /// </summary>
    public void ApplyThresholds()
    {
        var thresholds = _settings.Current.Thresholds;
        foreach (var row in Thresholds)
        {
            if (row.Read() is not { } read)
            {
                Error = $"{row.Label}: Enter a number.";
                return;
            }
            if (Settings.Thresholds.Problem(row.Metric, read) is { } problem)
            {
                Error = $"{row.Label}: {problem}";
                return;
            }
            thresholds = thresholds.With(row.Metric, read);
        }
        if (Save(s => s with { Thresholds = thresholds }, "Thresholds"))
            ShowThresholds();
    }

    /// <summary>Restores every Threshold to the spec's defaults and drops any drafts. If that can't be saved nothing changes.</summary>
    public void ResetThresholds()
    {
        if (Save(s => s with { Thresholds = new Settings.Thresholds() }, "Thresholds"))
            ShowThresholds();
    }

    private void ShowThresholds()
    {
        foreach (var row in Thresholds)
            row.Show(_settings.Current.Thresholds.For(row.Metric)!);
    }

    /// <summary>Why the last change didn't take effect, or <c>null</c>.</summary>
    public string? Error
    {
        get => _error;
        private set => SetField(ref _error, value);
    }

    // Whether the change was saved.
    private bool Save(Func<AppSettings, AppSettings> change, string what)
    {
        try
        {
            _settings.Change(change);
            Error = null;
            return true;
        }
        catch (Exception e)
        {
            _log.Error($"Couldn't save the {what}.", e);
            Error = $"Couldn't save the {what}. See the log for details.";
            return false;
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
/// One Metric's Thresholds in Settings: two number fields, Warm and Hot, holding drafts until the Settings window's
/// Apply. A field accepts only a number from 0 to 999.99 as it is typed (<see cref="Accepts"/>).
/// </summary>
public sealed partial class ThresholdViewModel : ObservableObject
{
    private MetricThresholds _applied;
    private string _warm;
    private string _hot;

    internal ThresholdViewModel(Metric metric, MetricThresholds applied)
    {
        Metric = metric;
        Label = $"{MetricCatalogue.DisplayName(metric.Component)} {metric.DisplayName.ToLowerInvariant()}";
        _applied = applied;
        _warm = Text(applied.Warm);
        _hot = Text(applied.Hot);
    }

    internal Metric Metric { get; }

    /// <summary>For example "CPU temperature" or "RAM usage".</summary>
    public string Label { get; }

    /// <summary>"°C" or "%".</summary>
    public string Unit => Metric.Unit;

    /// <summary>The Warm field, for example "70": the applied Threshold until it is edited.</summary>
    public string Warm
    {
        get => _warm;
        set => Edit(ref _warm, value);
    }

    /// <summary>The Hot field, for example "85": the applied Threshold until it is edited.</summary>
    public string Hot
    {
        get => _hot;
        set => Edit(ref _hot, value);
    }

    /// <summary>Whether either field differs from the applied Thresholds.</summary>
    public bool IsChanged => _warm != Text(_applied.Warm) || _hot != Text(_applied.Hot);

    /// <summary>
    /// Whether a field may hold this text: up to three digits, then optionally a point and up to two more, such as
    /// "85" or "92.5". Anything else, a sign, a space or a comma included, is refused as it is typed or pasted.
    /// </summary>
    public static bool Accepts(string text) => FieldText().IsMatch(text);

    /// <summary>The two fields as Thresholds, or null when either isn't a number.</summary>
    internal MetricThresholds? Read() =>
        Number(_warm) is { } warm && Number(_hot) is { } hot ? new MetricThresholds(warm, hot) : null;

    /// <summary>Shows newly applied Thresholds in both fields, dropping any draft.</summary>
    internal void Show(MetricThresholds applied)
    {
        _applied = applied;
        _warm = Text(applied.Warm);
        _hot = Text(applied.Hot);
        OnPropertyChanged(nameof(Warm));
        OnPropertyChanged(nameof(Hot));
        OnPropertyChanged(nameof(IsChanged));
    }

    private void Edit(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        var wasChanged = IsChanged;
        if (!SetField(ref field, value ?? "", name))
            return;
        if (IsChanged != wasChanged)
            OnPropertyChanged(nameof(IsChanged));
    }

    private static double? Number(string text) =>
        double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static string Text(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^\d{0,3}(\.\d{0,2})?$")]
    private static partial Regex FieldText();
}
