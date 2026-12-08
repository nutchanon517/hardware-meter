using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;
using ScottPlot;
using ScottPlot.WPF;

namespace HardwareMeter.App;

/// <summary>
/// A line graph of a Metric's Recent history over the last 10 minutes, optionally with a second Metric,
/// such as the Component's temperature, on a right-hand axis. Readings with no value are drawn as gaps.
/// </summary>
public sealed class HistoryGraph : ContentControl
{
    public static readonly DependencyProperty MetricProperty = DependencyProperty.Register(
        nameof(Metric), typeof(MetricViewModel), typeof(HistoryGraph), new PropertyMetadata(null, OnMetricChanged));

    public static readonly DependencyProperty SecondAxisMetricProperty = DependencyProperty.Register(
        nameof(SecondAxisMetric), typeof(MetricViewModel), typeof(HistoryGraph), new PropertyMetadata(null, OnMetricChanged));

    // The palette of the Dashboard's dark theme (App.xaml).
    private static readonly Color CardBackground = Color.FromHex("#26262C");
    private static readonly Color AxisText = Color.FromHex("#A0A0AB");
    private static readonly Color GridLine = Color.FromHex("#36363E");
    private static readonly Color MainLine = Color.FromHex("#4FA3FF");
    private static readonly Color SecondLine = Color.FromHex("#FF8A4C");

    private readonly WpfPlot _plot = new();
    private readonly Lock _redrawLock = new();
    private bool _redrawQueued;
    private bool _subscribed;

    public HistoryGraph()
    {
        // Display only: no pan or zoom, and the mouse wheel still scrolls the Dashboard.
        _plot.UserInputProcessor.Disable();
        _plot.IsHitTestVisible = false;
        Content = _plot;
        ApplyDarkTheme(_plot.Plot);

        // Subscribed only while shown: a collapsed card's graphs are released and no longer redrawn.
        Loaded += (_, _) =>
        {
            Subscribe(Metric, SecondAxisMetric);
            QueueRedraw();
        };
        Unloaded += (_, _) => Unsubscribe(Metric, SecondAxisMetric);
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
