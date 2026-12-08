using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;
using ScottPlot;
using ScottPlot.WPF;
using Brush = System.Windows.Media.Brush;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace HardwareMeter.App;

/// <summary>
/// A line graph of a Metric's Recent history over the last 10 minutes, optionally with a second Metric,
/// such as the Component's temperature, on a right-hand axis. Readings with no value are drawn as gaps.
/// With <see cref="ShowsHover"/>, hovering shows the time and every line's value at that point.
/// </summary>
public sealed class HistoryGraph : ContentControl
{
    public static readonly DependencyProperty MetricProperty = DependencyProperty.Register(
        nameof(Metric), typeof(MetricViewModel), typeof(HistoryGraph), new PropertyMetadata(null, OnMetricChanged));

    public static readonly DependencyProperty SecondAxisMetricProperty = DependencyProperty.Register(
        nameof(SecondAxisMetric), typeof(MetricViewModel), typeof(HistoryGraph), new PropertyMetadata(null, OnMetricChanged));

    public static readonly DependencyProperty ShowsHoverProperty = DependencyProperty.Register(
        nameof(ShowsHover), typeof(bool), typeof(HistoryGraph), new PropertyMetadata(false, OnShowsHoverChanged));

    // The palette of the Dashboard's dark theme (App.xaml).
    private static readonly Color CardBackground = Color.FromHex("#26262C");
    private static readonly Color AxisText = Color.FromHex("#A0A0AB");
    private static readonly Color GridLine = Color.FromHex("#36363E");
    private static readonly Color MainLine = Color.FromHex("#4FA3FF");
    private static readonly Color SecondLine = Color.FromHex("#FF8A4C");

    private readonly WpfPlot _plot = new();
    private readonly TextBlock _hoverText = new() { FontSize = 12 };
    private readonly Border _hoverTip;
    private Point? _hoverPosition;
    private readonly Lock _redrawLock = new();
    private bool _redrawQueued;
    private bool _subscribed;

    public HistoryGraph()
    {
        // No pan or zoom, and the mouse wheel still scrolls the Dashboard. Hit only while it shows a hover.
        _plot.UserInputProcessor.Disable();
        _plot.IsHitTestVisible = false;
        _plot.MouseMove += (_, e) =>
        {
            _hoverPosition = e.GetPosition(_plot);
            Redraw();
        };
        _plot.MouseLeave += (_, _) => EndHover();
        // The page, not the graph, scrolls under the mouse wheel.
        _plot.PreviewMouseWheel += (_, e) =>
        {
            e.Handled = true;
            RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = this });
        };
        _hoverTip = new Border
        {
            Child = _hoverText,
            Background = (Brush)Application.Current.FindResource("Control"),
            BorderBrush = (Brush)Application.Current.FindResource("ControlHover"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 4, 8, 4),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            VerticalAlignment = System.Windows.VerticalAlignment.Top,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
        };
        Content = new Grid { Children = { _plot, _hoverTip } };
        ApplyDarkTheme(_plot.Plot);

        // Subscribed only while shown: a closed Detail's graph, and every graph of a hidden page, such as the
        // Overview behind a Focus, is no longer redrawn; a graph removed from the window is released.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                Subscribe(Metric, SecondAxisMetric);
                QueueRedraw();
            }
            else
            {
                Unsubscribe(Metric, SecondAxisMetric);
                EndHover();
            }
        };
    }

    /// <summary>The Metric drawn against the left-hand axis.</summary>
    public MetricViewModel? Metric
    {
        get => (MetricViewModel?)GetValue(MetricProperty);
        set => SetValue(MetricProperty, value);
    }

    /// <summary>A Metric drawn against a right-hand axis, such as the Component's temperature.</summary>
    public MetricViewModel? SecondAxisMetric
    {
        get => (MetricViewModel?)GetValue(SecondAxisMetricProperty);
        set => SetValue(SecondAxisMetricProperty, value);
    }

    /// <summary>Whether hovering shows the time and the lines' values there; only in Focus.</summary>
    public bool ShowsHover
    {
        get => (bool)GetValue(ShowsHoverProperty);
        set => SetValue(ShowsHoverProperty, value);
    }

    private static void OnShowsHoverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var graph = (HistoryGraph)d;
        graph._plot.IsHitTestVisible = (bool)e.NewValue;
        if (!(bool)e.NewValue)
            graph.EndHover();
    }

    private MetricViewModel[] Lines() => new[] { Metric, SecondAxisMetric }.OfType<MetricViewModel>().ToArray();

    // Shows what is under the mouse, in seconds before the latest Reading as the time axis counts them; called on
    // every redraw, so the text follows each tick while the mouse stays still. Returns where to mark, if anywhere.
    private double? ShowHover()
    {
        if (_hoverPosition is not { } position)
            return null;
        var scale = _plot.DisplayScale;
        var x = _plot.Plot.GetCoordinates(new Pixel(position.X * scale, position.Y * scale)).X;
        var hover = x <= 0 && x >= -RecentHistory.Span.TotalSeconds ? GraphHover.At(Lines(), -x) : null;
        if (hover is null)
        {
            _hoverTip.Visibility = Visibility.Collapsed;
            return null;
        }

        _hoverText.Inlines.Clear();
        _hoverText.Inlines.Add(new Run(hover.Time) { Foreground = (Brush)Application.Current.FindResource("SecondaryText") });
        for (var i = 0; i < hover.Values.Count; i++)
        {
            var color = i == 0 ? MainLine : SecondLine;
            _hoverText.Inlines.Add(new Run("   " + hover.Values[i])
            {
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(color.R, color.G, color.B)),
            });
        }

        // Beside the mouse, kept inside the graph.
        _hoverTip.Visibility = Visibility.Visible;
        _hoverTip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var left = Math.Max(0, Math.Min(ActualWidth - _hoverTip.DesiredSize.Width, position.X + 12));
        _hoverTip.Margin = new Thickness(left, 4, 0, 0);
        return x;
    }

    private void EndHover()
    {
        _hoverTip.Visibility = Visibility.Collapsed;
        if (_hoverPosition is null)
            return;
        _hoverPosition = null;
        Redraw();
    }

    private static void OnMetricChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var graph = (HistoryGraph)d;
        if (!graph._subscribed)
            return;
        if (e.OldValue is MetricViewModel old)
            old.PropertyChanged -= graph.OnMetricPropertyChanged;
        if (e.NewValue is MetricViewModel metric)
            metric.PropertyChanged += graph.OnMetricPropertyChanged;
        graph.QueueRedraw();
    }

    private void Subscribe(params MetricViewModel?[] metrics)
    {
        if (_subscribed)
            return;
        _subscribed = true;
        foreach (var metric in metrics)
        {
            if (metric is not null)
                metric.PropertyChanged += OnMetricPropertyChanged;
        }
    }

    private void Unsubscribe(params MetricViewModel?[] metrics)
    {
        if (!_subscribed)
            return;
        _subscribed = false;
        foreach (var metric in metrics)
        {
            if (metric is not null)
                metric.PropertyChanged -= OnMetricPropertyChanged;
        }
    }

    // Raised on the Clock's thread. Both Metrics of a graph change on every tick; one redraw covers them.
    private void OnMetricPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MetricViewModel.History))
            QueueRedraw();
    }

    private void QueueRedraw()
    {
        lock (_redrawLock)
        {
            if (_redrawQueued)
                return;
            _redrawQueued = true;
        }

        Dispatcher.BeginInvoke(() =>
        {
            lock (_redrawLock)
                _redrawQueued = false;
            Redraw();
        });
    }

    private void Redraw()
    {
        var plot = _plot.Plot;
        plot.Clear();

        // Each History is read once: a tick on the Clock's thread may replace it while this draws.
        var main = Metric is { } m ? (Metric: m, History: m.History) : default;
        var second = SecondAxisMetric is { } s ? (Metric: s, History: s.History) : default;

        // Time runs along the bottom as seconds before the latest Reading, so the graph scrolls left.
        var latest = new[] { main.History, second.History }
            .Where(h => h is { Count: > 0 })
            .Select(h => h![^1].At)
            .DefaultIfEmpty()
            .Max();

        if (main.Metric is not null)
            AddLine(plot, main.Metric, main.History!, latest, plot.Axes.Left, MainLine, showLegend: second.Metric is not null);
        if (second.Metric is not null)
            AddLine(plot, second.Metric, second.History!, latest, plot.Axes.Right, SecondLine, showLegend: true);
        // Without a second Metric the right axis is only a margin, so the "0" time label isn't cut off.
        var hasSecondAxis = SecondAxisMetric is not null;
        plot.Axes.Right.TickLabelStyle.IsVisible = hasSecondAxis;
        plot.Axes.Right.MajorTickStyle.Length = hasSecondAxis ? 4 : 0;
        plot.Axes.Right.MinorTickStyle.Length = hasSecondAxis ? 2 : 0;
        plot.Axes.Right.MinimumSize = 14;
        if (!hasSecondAxis)
            plot.Axes.Right.Label.Text = "";

        plot.Axes.SetLimitsX(-RecentHistory.Span.TotalSeconds, 0);
        if (ShowHover() is { } hoverX)
            plot.Add.VerticalLine(hoverX, 1, AxisText);
        _plot.Refresh();
    }

    private static void AddLine(
        Plot plot, MetricViewModel metric, IReadOnlyList<Reading> history, DateTimeOffset latest, IYAxis axis, Color color, bool showLegend)
    {
        var xs = new double[history.Count];
        var ys = new double[history.Count];
        for (var i = 0; i < history.Count; i++)
        {
            xs[i] = (history[i].At - latest).TotalSeconds;
            ys[i] = history[i].Value ?? double.NaN; // NaN breaks the line: a gap, not a zero.
        }

        var line = plot.Add.ScatterLine(xs, ys, color);
        line.LineWidth = 1.5f;
        line.Axes.YAxis = axis;
        if (showLegend)
            line.LegendText = $"{metric.Name} ({metric.Unit})";

        axis.Label.Text = metric.Unit;
        var (bottom, top) = YRange(metric, history, ys);
        plot.Axes.SetLimitsY(bottom, top, axis);
    }

    /// <summary>
    /// 0 to 100 for a percentage, 0 to the total for a used/total Metric such as VRAM, otherwise from 0 to a
    /// little above the highest Reading, so the graph doesn't jump with every small change.
    /// </summary>
    private static (double Bottom, double Top) YRange(MetricViewModel metric, IReadOnlyList<Reading> history, double[] ys)
    {
        if (metric.Unit == "%")
            return (0, 100);
        if (history.LastOrDefault(r => r.Total is not null).Total is { } total and > 0)
            return (0, total);

        var highest = ys.Where(double.IsFinite).DefaultIfEmpty(0).Max();
        return (0, highest > 0 ? highest * 1.15 : 1);
    }

    private static void ApplyDarkTheme(Plot plot)
    {
        plot.FigureBackground.Color = CardBackground;
        plot.DataBackground.Color = CardBackground;
        plot.Axes.Color(AxisText);
        plot.Grid.MajorLineColor = GridLine;
        plot.Axes.Bottom.Label.Text = "Seconds ago";
        plot.Axes.Bottom.TickLabelStyle.FontSize = 11;
        plot.Axes.Left.TickLabelStyle.FontSize = 11;
        plot.Axes.Right.TickLabelStyle.FontSize = 11;
        plot.Axes.Bottom.Label.FontSize = 11;
        plot.Axes.Left.Label.FontSize = 11;
        plot.Axes.Right.Label.FontSize = 11;
        plot.Legend.BackgroundColor = CardBackground;
        plot.Legend.FontColor = AxisText;
        plot.Legend.OutlineColor = GridLine;
        plot.Legend.FontSize = 11;
        plot.Legend.Alignment = Alignment.UpperLeft;
    }
}
