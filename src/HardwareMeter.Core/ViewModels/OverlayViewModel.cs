using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.Core.ViewModels;

/// <summary>
/// The Overlay: a fixed set of five Metrics, and where and whether it is shown, which follow the live settings.
/// </summary>
public sealed class OverlayViewModel : ObservableObject
{
    private readonly LiveSettings _settings;
    private readonly IErrorLog _log;

    public OverlayViewModel(MonitoringCore monitoring, LiveSettings settings, IErrorLog log)
    {
        _settings = settings;
        _log = log;
        Metrics =
        [
            new("CPU temp", MetricCatalogue.CpuPackageTemperature, monitoring),
            new("CPU usage", MetricCatalogue.CpuUsage, monitoring),
            new("GPU temp", MetricCatalogue.GpuCoreTemperature, monitoring),
            new("GPU usage", MetricCatalogue.GpuUsage, monitoring),
            new("RAM usage", MetricCatalogue.RamUsage, monitoring),
        ];
        settings.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(IsVisible));
            OnPropertyChanged(nameof(Corner));
            OnPropertyChanged(nameof(Monitor));
        };
    }

    /// <summary>CPU temperature and usage, GPU temperature and usage, and RAM usage, in that order.</summary>
    public IReadOnlyList<OverlayMetricViewModel> Metrics { get; }

    /// <summary>Whether the Overlay is shown; hidden by default.</summary>
    public bool IsVisible => _settings.Current.OverlayVisible;

    /// <summary>The screen corner it is pinned to; top-right by default.</summary>
    public OverlayCorner Corner => _settings.Current.OverlayCorner;

    /// <summary>The chosen monitor's device name, or <c>null</c> for the primary monitor.</summary>
    public string? Monitor => _settings.Current.OverlayMonitor;

    /// <summary>
    /// Shows a hidden Overlay or hides a shown one, and remembers the choice. If it can't be saved the Overlay
    /// still toggles until the app closes, and the error is logged.
    /// </summary>
    public void Toggle()
    {
        AppSettings Toggled(AppSettings s) => s with { OverlayVisible = !s.OverlayVisible };
        try
        {
            _settings.Change(Toggled);
        }
        catch (Exception e)
        {
            _log.Error("Couldn't save whether the Overlay is shown.", e);
            _settings.ChangeUnsaved(Toggled);
        }
    }
}

/// <summary>One Metric on the Overlay: a short label and its current value.</summary>
public sealed class OverlayMetricViewModel : ObservableObject
{
    private string _valueText = Metric.Unavailable;

    public OverlayMetricViewModel(string label, Metric metric, MonitoringCore monitoring)
    {
        Label = label;
        monitoring.Updated += (_, _) => ValueText = metric.Format(monitoring.Current(metric));
    }

    /// <summary>A short name such as "CPU temp", short enough for the small panel.</summary>
    public string Label { get; }

    /// <summary>The formatted Reading, for example "57 °C", or "—" when it can't be read.</summary>
    public string ValueText
    {
        get => _valueText;
        private set => SetField(ref _valueText, value);
    }
}

/// <summary>Where the Overlay goes on screen.</summary>
public static class OverlayPlacement
{
    /// <summary>The chosen monitor while it is connected, otherwise the primary monitor.</summary>
    public static Display Choose(IReadOnlyList<Display> displays, string? monitor) =>
        displays.FirstOrDefault(d => monitor is not null && string.Equals(d.DeviceName, monitor, StringComparison.OrdinalIgnoreCase))
        ?? displays.FirstOrDefault(d => d.IsPrimary)
        ?? displays[0];

    /// <summary>The top-left pixel that puts a window of this size in a corner of the work area, inset by the margin.</summary>
    public static (int X, int Y) Position(PixelRect workArea, OverlayCorner corner, int width, int height, int margin)
    {
        var left = workArea.Left + margin;
        var right = workArea.Left + workArea.Width - margin - width;
        var top = workArea.Top + margin;
        var bottom = workArea.Top + workArea.Height - margin - height;
        return corner switch
        {
            OverlayCorner.TopLeft => (left, top),
            OverlayCorner.TopRight => (right, top),
            OverlayCorner.BottomLeft => (left, bottom),
            _ => (right, bottom),
        };
    }
}
