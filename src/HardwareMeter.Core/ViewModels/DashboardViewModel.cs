using System.ComponentModel;
using System.Runtime.CompilerServices;
using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using Component = HardwareMeter.Core.Monitoring.Component;

namespace HardwareMeter.Core.ViewModels;

/// <summary>
/// The Dashboard: one card per Component, in catalogue order, and the Component filter's toolbar that picks which
/// of them the Overview shows. It is in Overview, or in Focus on one Component after a card is opened; it always
/// starts in Overview.
/// </summary>
public sealed class DashboardViewModel : ObservableObject
{
    private readonly LiveSettings _settings;
    private readonly IErrorLog _log;
    private readonly IDisplays _displays;
    private double _width = DashboardLayout.FirstRunWidth;
    private double _height = DashboardLayout.FirstRunHeight;
    private Layout _layout;
    private double _cardWidth;
    private FocusViewModel? _focus;
    private ComponentCardViewModel _compactCard;
    private FocusArrangement _focusArrangement = FocusArrangement.For(Layout.Horizontal, DashboardLayout.FirstRunWidth);

    public DashboardViewModel(MonitoringCore monitoring, LiveSettings settings, IErrorLog log, IDisplays displays)
    {
        _settings = settings;
        _log = log;
        _displays = displays;
        Cards = MetricCatalogue.All
            .GroupBy(m => m.Component)
            .Select(g => new ComponentCardViewModel(
                g.Key,
                g.Select(m => new MetricViewModel(m, monitoring, settings)).ToArray(),
                settings,
                log))
            .ToArray();
        Filter = Cards.Select(c => new ComponentToggleViewModel(c.Component, settings, log)).ToArray();
        ShownCards = Shown();
        _compactCard = CardFor(settings.Current.CompactComponent);
        Arrange();

        var filter = settings.Current.ComponentFilter;
        settings.Changed += (_, _) => SetField(ref _compactCard, CardFor(settings.Current.CompactComponent), nameof(CompactCard));
        settings.Changed += (_, _) =>
        {
            if (settings.Current.ComponentFilter == filter)
                return;
            filter = settings.Current.ComponentFilter;
            ShownCards = Shown();
            OnPropertyChanged(nameof(ShownCards));
            Arrange();
        };
    }

    /// <summary>Every Component's card, whether or not the Component filter shows it.</summary>
    public IReadOnlyList<ComponentCardViewModel> Cards { get; }

    /// <summary>The Component filter's toolbar: one toggle per Component, in catalogue order.</summary>
    public IReadOnlyList<ComponentToggleViewModel> Filter { get; }

    /// <summary>The cards the Component filter lets through, in catalogue order; never none.</summary>
    public IReadOnlyList<ComponentCardViewModel> ShownCards { get; private set; }

    /// <summary>How the Overview arranges its cards; picked by <see cref="Resize"/> from the content size alone.</summary>
    public Layout Layout
    {
        get => _layout;
        private set => SetField(ref _layout, value);
    }

    /// <summary>Each card's width in Horizontal and Full; NaN in Vertical, where a card takes the whole width.</summary>
    public double CardWidth
    {
        get => _cardWidth;
        private set
        {
            // NaN never equals itself, so it is compared by value here.
            if (_cardWidth.Equals(value))
                return;
            _cardWidth = value;
            OnPropertyChanged(nameof(CardWidth));
        }
    }

    /// <summary>
    /// The Compact Component's card: the one Component Compact shows in Overview, picked from any of
    /// <see cref="Cards"/> whether or not the Component filter shows it. CPU until the user picks one. The choice is
    /// remembered; if it can't be saved it still applies until the app closes, and the error is logged.
    /// </summary>
    public ComponentCardViewModel CompactCard
    {
        get => _compactCard;
        set
        {
            if (value == _compactCard)
                return;
            AppSettings Changed(AppSettings s) => s with { CompactComponent = value.Component };
            try
            {
                _settings.Change(Changed);
            }
            catch (Exception e)
            {
                _log.Error($"Couldn't save {value.Title} as the Compact Component.", e);
                _settings.ChangeUnsaved(Changed);
            }
        }
    }

    /// <summary>The Component shown in Focus, or null while the Dashboard is in Overview.</summary>
    public FocusViewModel? Focus
    {
        get => _focus;
        private set
        {
            if (SetField(ref _focus, value))
                OnPropertyChanged(nameof(IsInFocus));
        }
    }

    /// <summary>Whether the Dashboard is in Focus rather than Overview.</summary>
    public bool IsInFocus => Focus is not null;

    /// <summary>How Focus arranges its sections for the current Layout and width.</summary>
    public FocusArrangement FocusArrangement
    {
        get => _focusArrangement;
        private set => SetField(ref _focusArrangement, value);
    }

    /// <summary>Opens a card's Component in Focus. Not remembered: every run starts in Overview.</summary>
    public void Open(ComponentCardViewModel card) => Focus = new FocusViewModel(card) { Arrangement = FocusArrangement };

    /// <summary>Returns from Focus to the Overview, as it was left. Does nothing in Overview.</summary>
    public void Back() => Focus = null;

    /// <summary>The window's content (title bar excluded) is now this size, in device-independent pixels.</summary>
    public void Resize(double width, double height)
    {
        _width = width;
        _height = height;
        Arrange();
    }

    /// <summary>
    /// Where the window opens, in physical pixels: where it was left, or on the primary monitor when that spot is no
    /// longer on a connected monitor. Null on a first run, when the window opens at its default size.
    /// </summary>
    public PixelRect? StartBounds() => DashboardPlacement.Restore(_settings.Current.DashboardBounds, _displays.All());

    /// <summary>
    /// Remembers the window's size and position, in physical pixels. If they can't be saved they last until the app
    /// closes, and the error is logged.
    /// </summary>
    public void RememberBounds(PixelRect bounds)
    {
        AppSettings Changed(AppSettings s) => s with { DashboardBounds = bounds };
        try
        {
            _settings.Change(Changed);
        }
        catch (Exception e)
        {
            _log.Error("Couldn't save the Dashboard's size and position.", e);
            _settings.ChangeUnsaved(Changed);
        }
    }

    private void Arrange()
    {
        Layout = DashboardLayout.For(_width, _height);
        (_, CardWidth) = DashboardLayout.Arrange(Layout, _width, ShownCards.Count);
        FocusArrangement = FocusArrangement.For(Layout, _width);
        if (Focus is not null)
            Focus.Arrangement = FocusArrangement;
    }

    private ComponentCardViewModel CardFor(Component component) => Cards.Single(c => c.Component == component);

    private ComponentCardViewModel[] Shown() =>
        Cards.Where(c => _settings.Current.ComponentFilter.Contains(c.Component)).ToArray();
}

/// <summary>
/// One Component's toggle in the Component filter's toolbar. At least one Component stays selected: turning off the
/// last one does nothing. The choice is remembered; if it can't be saved it still applies until the app closes, and
/// the error is logged.
/// </summary>
public sealed class ComponentToggleViewModel : ObservableObject
{
    private readonly Component _component;
    private readonly LiveSettings _settings;
    private readonly IErrorLog _log;

    public ComponentToggleViewModel(Component component, LiveSettings settings, IErrorLog log)
    {
        _component = component;
        _settings = settings;
        _log = log;
        Title = MetricCatalogue.DisplayName(component);

        var wasSelected = IsSelected;
        settings.Changed += (_, _) =>
        {
            if (IsSelected == wasSelected)
                return;
            wasSelected = IsSelected;
            OnPropertyChanged(nameof(IsSelected));
        };
    }

    public string Title { get; }

    /// <summary>Whether the Overview shows this Component's card. Turning off the last selected one does nothing.</summary>
    public bool IsSelected
    {
        get => _settings.Current.ComponentFilter.Contains(_component);
        set
        {
            if (!value && _settings.Current.ComponentFilter.SequenceEqual([_component]))
            {
                // The view's button has already turned itself off; it is told to show this one on again.
                OnPropertyChanged(nameof(IsSelected));
                return;
            }
            AppSettings Changed(AppSettings s) => s with { ComponentFilter = s.ComponentFilter.With(_component, value) };
            try
            {
                _settings.Change(Changed);
            }
            catch (Exception e)
            {
                _log.Error($"Couldn't save whether the Dashboard shows {Title}.", e);
                _settings.ChangeUnsaved(Changed);
            }
        }
    }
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
        KeyMetrics = MetricCatalogue.Key(component).Select(k => metrics.Single(m => m.Metric == k)).ToArray();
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

    /// <summary>The Component this card shows.</summary>
    public Component Component => _component;

    public IReadOnlyList<MetricViewModel> Metrics { get; }

    /// <summary>The Metrics Compact shows as large numbers, in catalogue order (<see cref="MetricCatalogue.Key"/>).</summary>
    public IReadOnlyList<MetricViewModel> KeyMetrics { get; }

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

/// <summary>
/// One Component on a page of its own, always with its full Detail: every Metric's current value (with a bar where
/// it is bounded), the main graph, a min / average / max table and a graph for every Metric.
/// </summary>
public sealed class FocusViewModel : ObservableObject
{
    private FocusArrangement _arrangement = FocusArrangement.For(Layout.Vertical, 0);

    public FocusViewModel(ComponentCardViewModel card)
    {
        Title = card.Title;
        Metrics = card.Metrics;
        MainGraph = card.MainGraph;
        MainGraphTitle = MainGraph.Temperature is null
            ? $"{MainGraph.Metric.Name}, last 10 minutes"
            : $"{MainGraph.Metric.Name} and temperature, last 10 minutes";
    }

    /// <summary>The Component's name, beside Back.</summary>
    public string Title { get; }

    /// <summary>Every Metric of the Component, in catalogue order: for the values, the table and one graph each.</summary>
    public IReadOnlyList<MetricViewModel> Metrics { get; }

    /// <summary>The main Metric, with the Component's temperature on a second axis where it has one.</summary>
    public MainGraphViewModel MainGraph { get; }

    /// <summary>The main graph's heading, for example "Usage and temperature, last 10 minutes".</summary>
    public string MainGraphTitle { get; }

    /// <summary>How the sections are arranged; follows the Dashboard's Layout.</summary>
    public FocusArrangement Arrangement
    {
        get => _arrangement;
        set => SetField(ref _arrangement, value);
    }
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
    private double? _fraction;
    private Band? _band;

    public MetricViewModel(Metric metric, MonitoringCore monitoring, LiveSettings settings)
    {
        Metric = metric;
        _band = settings.Current.Thresholds.BandOf(metric, null);
        monitoring.Updated += (_, _) =>
        {
            var reading = monitoring.Current(metric);
            Show(reading, monitoring.History(metric));
            Band = settings.Current.Thresholds.BandOf(metric, reading);
        };
        settings.Changed += (_, _) => Band = settings.Current.Thresholds.BandOf(metric, monitoring.Current(metric));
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

    /// <summary>
    /// The current Reading's Band against the Metric's Thresholds, which colours the value; null for a Metric that has
    /// no Thresholds. Follows a Threshold change at once.
    /// </summary>
    public Band? Band
    {
        get => _band;
        private set => SetField(ref _band, value);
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

    /// <summary>
    /// How full a bounded Metric is, from 0 to 1: a percentage out of 100, or a used/total Metric's used out of its
    /// total. Null for an unbounded Metric, such as a temperature, or while there is no value.
    /// </summary>
    public double? Fraction
    {
        get => _fraction;
        private set => SetField(ref _fraction, value);
    }

    private void Show(Reading? reading, IReadOnlyList<Reading> history)
    {
        ValueText = Metric.Format(reading);
        Fraction = reading switch
        {
            { Value: { } value, Total: { } total } when total > 0 => Math.Clamp(value / total, 0, 1),
            { Value: { } value } when Metric.Unit == "%" => Math.Clamp(value / 100, 0, 1),
            _ => null,
        };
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
