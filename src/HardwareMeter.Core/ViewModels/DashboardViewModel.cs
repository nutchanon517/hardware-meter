using System.ComponentModel;
using System.Runtime.CompilerServices;
using HardwareMeter.Core.Monitoring;
using Component = HardwareMeter.Core.Monitoring.Component;

namespace HardwareMeter.Core.ViewModels;

/// <summary>The Dashboard: one card per Component, in catalogue order.</summary>
public sealed class DashboardViewModel
{
    public DashboardViewModel(MonitoringCore monitoring)
    {
        Cards = MetricCatalogue.All
            .GroupBy(m => m.Component)
            .Select(g => new ComponentCardViewModel(
                g.Key,
                g.Select(m => new MetricViewModel(m, monitoring)).ToArray()))
            .ToArray();
    }

    public IReadOnlyList<ComponentCardViewModel> Cards { get; }
}

/// <summary>
/// One Component's card on the Dashboard: its Metrics, a graph of its main Metric and, when expanded,
/// a graph for every Metric.
/// </summary>
public sealed class ComponentCardViewModel : ObservableObject
{
    private bool _isExpanded;

    public ComponentCardViewModel(Component component, IReadOnlyList<MetricViewModel> metrics)
    {
        Title = MetricCatalogue.DisplayName(component);
        Metrics = metrics;
        var temperature = MetricCatalogue.Temperature(component);
        MainGraph = new MainGraphViewModel(
            metrics.Single(m => m.Metric == MetricCatalogue.Main(component)),
            temperature is null ? null : metrics.Single(m => m.Metric == temperature));
    }

    public string Title { get; }

    public IReadOnlyList<MetricViewModel> Metrics { get; }

    /// <summary>The graph always shown on the card.</summary>
    public MainGraphViewModel MainGraph { get; }

    /// <summary>Whether the card shows a graph for every Metric.</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetField(ref _isExpanded, value))
                OnPropertyChanged(nameof(ExpandedGraphs));
        }
    }

    /// <summary>The Metrics graphed one by one: all of them while expanded, none while collapsed.</summary>
    public IReadOnlyList<MetricViewModel> ExpandedGraphs => IsExpanded ? Metrics : [];
}

/// <summary>A card's main graph: its main Metric, and its temperature on a second axis where it has one.</summary>
public sealed record MainGraphViewModel(MetricViewModel Metric, MetricViewModel? Temperature);

/// <summary>One Metric's current value and Recent history as shown on a card.</summary>
public sealed class MetricViewModel : ObservableObject
{
    public const string Unavailable = "—";

    private string _valueText = Unavailable;
    private string? _unavailableReason;
    private IReadOnlyList<Reading> _history = [];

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

    private void Show(Reading? reading, IReadOnlyList<Reading> history)
    {
        ValueText = reading?.Value is { } value ? Metric.Format(value, reading.Value.Total) : Unavailable;
        UnavailableReason = reading?.Reason?.Describe();
        History = history;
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
