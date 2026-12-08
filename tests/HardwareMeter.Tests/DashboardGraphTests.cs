using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardGraphTests
{
    [Theory]
    [InlineData("CPU", "Usage", "Temperature")]
    [InlineData("GPU", "Usage", "Temperature")]
    [InlineData("RAM", "Usage", null)]
    [InlineData("Disk", "Read", "Temperature")]
    [InlineData("Network", "Download", null)]
    public void Each_card_graphs_its_main_Metric_with_its_temperature_on_a_second_axis_where_it_has_one(
        string card, string main, string? temperature)
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        var graph = app.Card(card).MainGraph;

        Assert.Equal(main, graph.Metric.Name);
        Assert.Equal(temperature, graph.Temperature?.Name);
    }

    [Fact]
    public void The_main_graph_plots_the_same_Recent_history_as_the_card_s_Metrics()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();
        app.Sensors.Set("Cpu", "Load", "CPU Total", 42f);
        app.Sensors.Set("Cpu", "Temperature", "CPU Package", 86f);
        app.Clock.Tick();

        var graph = app.Card("CPU").MainGraph;
        Assert.Equal([0.82, 42], graph.Metric.History.Select(r => Math.Round(r.Value!.Value, 2)));
        Assert.Equal([57, 86], graph.Temperature!.History.Select(r => r.Value));
    }

    [Fact]
    public void A_card_starts_collapsed_with_no_graph_per_Metric()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        var card = app.Card("GPU");

        Assert.False(card.IsExpanded);
        Assert.Empty(card.ExpandedGraphs);
    }

    [Fact]
    public void Expanding_a_card_shows_one_graph_per_Metric_in_catalogue_order()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("GPU");

        card.IsExpanded = true;

        Assert.Equal(card.Metrics, card.ExpandedGraphs);
    }

    [Fact]
    public void Collapsing_a_card_hides_its_graphs_again()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("Disk");
        card.IsExpanded = true;

        card.IsExpanded = false;

        Assert.Empty(card.ExpandedGraphs);
    }

    [Fact]
    public void Expanding_one_card_leaves_the_others_collapsed()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Card("CPU").IsExpanded = true;

        Assert.All(app.Dashboard.Cards.Skip(1), c => Assert.False(c.IsExpanded));
    }

    [Fact]
    public void Expanding_a_card_notifies_the_view()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("RAM");
        var changed = new List<string?>();
        card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        card.IsExpanded = true;

        Assert.Contains(nameof(ComponentCardViewModel.IsExpanded), changed);
        Assert.Contains(nameof(ComponentCardViewModel.ExpandedGraphs), changed);
    }
}
