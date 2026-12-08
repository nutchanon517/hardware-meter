using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardFocusTests
{
    [Fact]
    public void The_Dashboard_starts_in_Overview()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Null(app.Dashboard.Focus);
        Assert.False(app.Dashboard.IsInFocus);
    }

    [Fact]
    public void Opening_a_card_shows_its_Component_in_Focus()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("GPU");

        app.Dashboard.Open(card);

        Assert.True(app.Dashboard.IsInFocus);
        Assert.Equal("GPU", app.Dashboard.Focus!.Title);
        Assert.Same(card.MainGraph, app.Dashboard.Focus.MainGraph);
    }

    [Theory]
    [InlineData("CPU", new[] { "Usage", "Temperature", "Clock", "Power" })]
    [InlineData("GPU", new[] { "Usage", "Temperature", "Memory temperature", "VRAM", "Power" })]
    [InlineData("Network", new[] { "Download", "Upload" })]
    public void Focus_shows_every_Metric_of_its_Component(string card, string[] metrics)
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Dashboard.Open(app.Card(card));

        Assert.Equal(metrics, app.Dashboard.Focus!.Metrics.Select(m => m.Name));
        Assert.Equal(app.Card(card).Metrics, app.Dashboard.Focus.Metrics);
    }

    [Theory]
    [InlineData("CPU", "Usage and temperature, last 10 minutes")]
    [InlineData("RAM", "Usage, last 10 minutes")]
    [InlineData("Disk", "Read and temperature, last 10 minutes")]
    public void Focus_titles_its_main_graph(string card, string title)
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Dashboard.Open(app.Card(card));

        Assert.Equal(title, app.Dashboard.Focus!.MainGraphTitle);
    }

    [Fact]
    public void Back_returns_to_the_Overview_unchanged()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Toggle("Network").IsSelected = false;
        app.Card("CPU").IsDetailOpen = true;
        app.Dashboard.Resize(1100, 640);
        var shown = app.Dashboard.ShownCards;

        app.Dashboard.Open(app.Card("CPU"));
        app.Dashboard.Back();

        Assert.Null(app.Dashboard.Focus);
        Assert.False(app.Dashboard.IsInFocus);
        Assert.Same(shown, app.Dashboard.ShownCards);
        Assert.True(app.Card("CPU").IsDetailOpen);
        Assert.Equal(Layout.Full, app.Dashboard.Layout);
    }

    [Fact]
    public void Back_in_Overview_does_nothing()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var changed = new List<string?>();
        app.Dashboard.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Dashboard.Back();

        Assert.Null(app.Dashboard.Focus);
        Assert.Empty(changed);
    }

    [Fact]
    public void Opening_and_leaving_Focus_notifies_the_view()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var changed = new List<string?>();
        app.Dashboard.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Dashboard.Open(app.Card("RAM"));
        Assert.Equal([nameof(DashboardViewModel.Focus), nameof(DashboardViewModel.IsInFocus)], changed);

        changed.Clear();
        app.Dashboard.Back();
        Assert.Equal([nameof(DashboardViewModel.Focus), nameof(DashboardViewModel.IsInFocus)], changed);
    }

    [Fact]
    public void Focus_rearranges_with_the_Dashboard_s_Layout()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.Open(app.Card("CPU"));

        app.Dashboard.Resize(420, 600);
        Assert.Equal(Layout.Vertical, app.Dashboard.Layout);

        app.Dashboard.Resize(1100, 640);
        Assert.Equal(Layout.Full, app.Dashboard.Layout);
        Assert.Equal("CPU", app.Dashboard.Focus!.Title);
    }

    [Fact]
    public void A_restart_opens_in_Overview_even_if_Focus_was_left_open()
    {
        var store = new InMemorySettingsStore();
        var first = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        first.Dashboard.Open(first.Card("Disk"));
        first.Card("CPU").IsDetailOpen = true; // Saves the settings while Focus is open.

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Null(restarted.Dashboard.Focus);
    }

    [Fact]
    public void Bounded_Metrics_have_a_bar_filled_to_their_share()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Percentages fill to their value out of 100; used/total Metrics to used out of total.
        Assert.Equal(0.0082, app.CpuMetric("Usage").Fraction!.Value, 4);
        Assert.Equal(0.873, app.RamMetric("Usage").Fraction!.Value, 3);
        Assert.Equal(27.70 / 31.73, app.RamMetric("Used").Fraction!.Value, 2);
    }

    [Fact]
    public void Unbounded_Metrics_have_no_bar()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        Assert.Null(app.CpuMetric("Temperature").Fraction);
        Assert.Null(app.CpuMetric("Clock").Fraction);
        Assert.Null(app.NetworkMetric("Download").Fraction);
    }

    [Fact]
    public void A_bounded_Metric_with_no_value_has_no_bar()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Remove("Memory", "Data", "Memory Available");

        app.Clock.Tick();

        Assert.Null(app.RamMetric("Used").Fraction);
    }

    [Fact]
    public void A_bar_never_overfills()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Load", "CPU Total", 104f);

        app.Clock.Tick();

        Assert.Equal(1, app.CpuMetric("Usage").Fraction);
    }
}

public class GraphHoverTests
{
    [Fact]
    public void Hovering_shows_the_time_and_every_line_s_value_at_that_point()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Load", "CPU Total", 42f);
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 70f);
        app.Clock.Tick();
        app.Sensors.Set("Cpu", "Load", "CPU Total", 10f);
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 60f);
        for (var i = 0; i < 135; i++)
            app.Clock.Tick();

        var hover = GraphHover.At(app.Card("CPU").MainGraph.Metrics, secondsAgo: 135);

        Assert.Equal("2:15 ago", hover!.Time);
        Assert.Equal(["42.0 %", "70 °C"], hover.Values);
    }

    [Fact]
    public void Hovering_picks_the_nearest_Reading()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Set("Cpu", "Load", "CPU Total", 42f);
        app.Clock.Tick();
        app.Sensors.Set("Cpu", "Load", "CPU Total", 10f);
        for (var i = 0; i < 5; i++)
            app.Clock.Tick();

        var hover = GraphHover.At([app.CpuMetric("Usage")], secondsAgo: 4.6);

        Assert.Equal("0:05 ago", hover!.Time);
        Assert.Equal(["42.0 %"], hover.Values);
    }

    [Fact]
    public void The_latest_Reading_is_now()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        app.Clock.Tick();

        Assert.Equal("now", GraphHover.At([app.CpuMetric("Usage")], secondsAgo: 0.2)!.Time);
    }

    [Fact]
    public void A_used_total_Metric_shows_only_its_value_and_a_gap_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        app.Sensors.Remove("Memory", "Data", "Memory Available");
        app.Clock.Tick();

        Assert.Equal(["27.7 GB"], GraphHover.At([app.RamMetric("Used")], secondsAgo: 1)!.Values);
        Assert.Equal(["—"], GraphHover.At([app.RamMetric("Used")], secondsAgo: 0)!.Values);
    }

    [Fact]
    public void Hovering_before_the_Recent_history_starts_shows_nothing()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        for (var i = 0; i < 10; i++)
            app.Clock.Tick();

        Assert.Null(GraphHover.At([app.CpuMetric("Usage")], secondsAgo: 300));
    }

    [Fact]
    public void Hovering_a_graph_with_no_Readings_yet_shows_nothing()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Null(GraphHover.At([app.CpuMetric("Usage")], secondsAgo: 10));
    }
}

public class FocusArrangementTests
{
    [Fact]
    public void Vertical_stacks_the_sections_in_one_column()
    {
        var a = FocusArrangement.For(Layout.Vertical, 420);

        Assert.Equal([0, 1, 2, 3], new[] { a.Now, a.MainGraph, a.Table, a.Graphs }.Select(s => s.Row));
        Assert.All(new[] { a.Now, a.MainGraph, a.Table, a.Graphs }, s =>
        {
            Assert.Equal(FocusArrangement.Middle, s.Column);
            Assert.Equal(1, s.ColumnSpan);
            Assert.True(double.IsNaN(s.Width));
        });
        Assert.Equal(1, a.GraphColumns);
    }

    [Fact]
    public void Horizontal_puts_values_main_graph_and_table_side_by_side_over_a_row_of_graphs()
    {
        var a = FocusArrangement.For(Layout.Horizontal, 960);

        Assert.Equal(new FocusSection(0, FocusArrangement.Left, Width: 220), a.Now);
        Assert.Equal(new FocusSection(0, FocusArrangement.Middle), a.MainGraph);
        Assert.Equal(new FocusSection(0, FocusArrangement.Right, Width: 260), a.Table);
        Assert.Equal(new FocusSection(1, FocusArrangement.Left, ColumnSpan: 3), a.Graphs);
    }

    [Fact]
    public void Full_puts_values_over_the_table_beside_a_tall_main_graph_over_a_grid_of_graphs()
    {
        var a = FocusArrangement.For(Layout.Full, 1100);

        Assert.Equal(new FocusSection(0, FocusArrangement.Left, Width: 280), a.Now);
        Assert.Equal(new FocusSection(0, FocusArrangement.Middle, ColumnSpan: 2, RowSpan: 2), a.MainGraph);
        Assert.Equal(new FocusSection(1, FocusArrangement.Left, Width: 280), a.Table);
        Assert.Equal(new FocusSection(2, FocusArrangement.Left, ColumnSpan: 3), a.Graphs);
        Assert.True(a.MainGraphHeight > FocusArrangement.For(Layout.Horizontal, 1100).MainGraphHeight);
    }

    [Theory]
    [InlineData(700, 2)]
    [InlineData(1100, 3)]
    [InlineData(1920, 6)]
    public void Full_s_graphs_fill_as_many_columns_as_fit_at_260_wide(double width, int columns)
    {
        Assert.Equal(columns, FocusArrangement.For(Layout.Full, width).GraphColumns);
    }

    [Fact]
    public void The_Dashboard_s_Focus_arrangement_follows_its_Layout()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.Open(app.Card("CPU"));

        app.Dashboard.Resize(1100, 640);
        Assert.Equal(FocusArrangement.For(Layout.Full, 1100), app.Dashboard.FocusArrangement);

        app.Dashboard.Resize(420, 600);
        Assert.Equal(FocusArrangement.For(Layout.Vertical, 420), app.Dashboard.FocusArrangement);
        Assert.Equal(app.Dashboard.FocusArrangement, app.Dashboard.Focus!.Arrangement);
    }

    [Fact]
    public void A_Focus_opens_arranged_for_the_current_Layout()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.Resize(1100, 640);

        app.Dashboard.Open(app.Card("GPU"));

        Assert.Equal(FocusArrangement.For(Layout.Full, 1100), app.Dashboard.Focus!.Arrangement);
    }

    [Theory]
    [InlineData(Layout.Vertical, false)]
    [InlineData(Layout.Horizontal, true)]
    [InlineData(Layout.Full, false)]
    public void Only_Horizontal_puts_the_graphs_in_a_sideways_row(Layout layout, bool row)
    {
        Assert.Equal(row, FocusArrangement.For(layout, 1100).GraphsInARow);
    }
}
