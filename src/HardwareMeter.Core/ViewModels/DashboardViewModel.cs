using System.ComponentModel;
using System.Runtime.CompilerServices;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using Component = HardwareMeter.Core.Monitoring.Component;

namespace HardwareMeter.Core.ViewModels;

/// <summary>The Dashboard: one card per Component, in catalogue order.</summary>
public sealed class DashboardViewModel
{
    public DashboardViewModel(MonitoringCore monitoring, LiveSettings settings, IErrorLog log)
    {
        Cards = MetricCatalogue.All
            .GroupBy(m => m.Component)
            .Select(g => new ComponentCardViewModel(
                g.Key,
                g.Select(m => new MetricViewModel(m, monitoring)).ToArray(),
                settings,
                log))
            .ToArray();
    }

    public IReadOnlyList<ComponentCardViewModel> Cards { get; }
}

/// <summary>
/// One Component's card on the Dashboard: its Metrics' current values and, while its Detail is open, its main
/// graph with the min / average / max of the graphed Metrics. Whether the Detail is open is remembered.
/// </summary>
public sealed class ComponentCardViewModel : ObservableObject
{
    private readonly Component _component;
    private readonly LiveSettings _settings;
    private readonly IErrorLog _log;

    public ComponentCardViewModel(
        Component component, IReadOnlyList<MetricViewModel> metrics, LiveSettings settings, IErrorLog log)
    {
        _component = component;
        _settings = settings;
        _log = log;
        Title = MetricCatalogue.DisplayName(component);
        Metrics = metrics;
        var temperature = MetricCatalogue.Temperature(component);
        MainGraph = new MainGraphViewModel(
            metrics.Single(m => m.Metric == MetricCatalogue.Main(component)),
            temperature is null ? null : metrics.Single(m => m.Metric == temperature));

        var wasOpen = IsDetailOpen;
        settings.Changed += (_, _) =>
        {
            if (IsDetailOpen == wasOpen)
                return;
            wasOpen = IsDetailOpen;
            OnPropertyChanged(nameof(IsDetailOpen));
            OnPropertyChanged(nameof(OpenDetail));
        };
    }

    public string Title { get; }

    public IReadOnlyList<MetricViewModel> Metrics { get; }

    /// <summary>The graph the Detail shows.</summary>
    public MainGraphViewModel MainGraph { get; }

    /// <summary>
    /// Whether the card shows its Detail; closed by default. Opening or closing it is remembered. If that can't be
    /// saved it still opens or closes until the app closes, and the error is logged.
    /// </summary>
    public bool IsDetailOpen
    {
        get => _settings.Current.OpenDetails.Contains(_component);
        set
        {
            AppSettings Changed(AppSettings s) => s with { OpenDetails = s.OpenDetails.With(_component, value) };
            try
            {
                _settings.Change(Changed);
            }
            catch (Exception e)
            {
                _log.Error($"Couldn't save whether the {Title} card's Detail is open.", e);
                _settings.ChangeUnsaved(Changed);
            }
        }
    }

    /// <summary>The Detail while it is open, otherwise null, so a closed card's graph isn't kept or redrawn.</summary>
    public MainGraphViewModel? OpenDetail => IsDetailOpen ? MainGraph : null;
}

/// <summary>A card's main graph: its main Metric, and its temperature on a second axis where it has one.</summary>
public sealed record MainGraphViewModel(MetricViewModel Metric, MetricViewModel? Temperature)
{
    /// <summary>The graphed Metrics, main first, for the Detail's min / average / max table.</summary>
    public IReadOnlyList<MetricViewModel> Metrics { get; } = Temperature is null ? [Metric] : [Metric, Temperature];
}

/// <summary>One Metric's current value and Recent history as shown on a card.</summary>
public sealed class MetricViewModel : ObservableObject
{
    public const string Unavailable = Metric.Unavailable;

    private string _valueText = Unavailable;
    private string? _unavailableReason;
    private IReadOnlyList<Reading> _history = [];
    private string _minText = Unavailable;
    private string _averageText = Unavailable;
    private string _maxText = Unavailable;

    public MetricViewModel(Metric metric, MonitoringCore monitoring)
    {
        Metric = metric;
        monitoring.Updated += (_, _) => Show(monitoring.Current(metric), monitoring.History(metric));
    }

    public Metric Metric { get; }

    public string Name => Metric.DisplayName;

    /// <summary>The unit a graph's axis is labelled with, for example "%" or "°C".</summary>
    public string Unit => Metric.Unit;

    public string ValueText
    {
        get => _valueText;
        private set => SetField(ref _valueText, value);
    }

    /// <summary>Why the value shows "—", for the tooltip; null while it shows a value or before the first tick.</summary>
    public string? UnavailableReason
    {
        get => _unavailableReason;
        private set => SetField(ref _unavailableReason, value);
    }

    /// <summary>
    /// The Recent history, oldest first: at most the last 600 Readings. A Reading with no value is a gap.
    /// Replaced, never changed, on each tick.
    /// </summary>
    public IReadOnlyList<Reading> History
    {
        get => _history;
        private set => SetField(ref _history, value);
    }

    /// <summary>The lowest value over the Recent history, or "—" when it has no value.</summary>
    public string MinText
    {
        get => _minText;
        private set => SetField(ref _minText, value);
    }

    /// <summary>The average value over the Recent history, leaving out gaps, or "—" when it has no value.</summary>
    public string AverageText
    {
        get => _averageText;
        private set => SetField(ref _averageText, value);
    }

    /// <summary>The highest value over the Recent history, or "—" when it has no value.</summary>
    public string MaxText
    {
        get => _maxText;
        private set => SetField(ref _maxText, value);
    }

    private void Show(Reading? reading, IReadOnlyList<Reading> history)
    {
        ValueText = Metric.Format(reading);
        UnavailableReason = reading?.Reason?.Describe();
        History = history;
        var summary = HistorySummary.Of(history);
        MinText = summary is { Min: var min } ? Metric.Format(min) : Unavailable;
        AverageText = summary is { Average: var average } ? Metric.Format(average) : Unavailable;
        MaxText = summary is { Max: var max } ? Metric.Format(max) : Unavailable;
    }
}

/// <summary>Raises <see cref="PropertyChanged"/> when a property changes.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(name!);
        return true;
    }
}
