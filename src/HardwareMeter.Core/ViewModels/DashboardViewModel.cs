using System.ComponentModel;
using System.Runtime.CompilerServices;
using HardwareMeter.Core.Monitoring;

namespace HardwareMeter.Core.ViewModels;

/// <summary>The Dashboard: one card per Component, in catalogue order.</summary>
public sealed class DashboardViewModel
{
    public DashboardViewModel(MonitoringCore monitoring)
    {
        Cards = MetricCatalogue.All
            .GroupBy(m => m.Component)
            .Select(g => new ComponentCardViewModel(
                MetricCatalogue.DisplayName(g.Key),
                g.Select(m => new MetricViewModel(m, monitoring)).ToArray()))
            .ToArray();
    }

    public IReadOnlyList<ComponentCardViewModel> Cards { get; }
}

/// <summary>One Component's card on the Dashboard.</summary>
public sealed record ComponentCardViewModel(string Title, IReadOnlyList<MetricViewModel> Metrics);

/// <summary>One Metric's current value as shown on a card.</summary>
public sealed class MetricViewModel : INotifyPropertyChanged
{
    public const string Unavailable = "—";

    private readonly Metric _metric;
    private string _valueText = Unavailable;
    private string? _unavailableReason;

    public MetricViewModel(Metric metric, MonitoringCore monitoring)
    {
        _metric = metric;
        monitoring.Updated += (_, _) => Show(monitoring.Current(metric));
    }

    public string Name => _metric.DisplayName;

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

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Show(Reading? reading)
    {
        ValueText = reading?.Value is { } value ? _metric.Format(value, reading.Value.Total) : Unavailable;
        UnavailableReason = reading?.Reason?.Describe();
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
