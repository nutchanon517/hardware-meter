using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardDetailTests
{
    [Fact]
    public void Every_card_starts_with_its_Detail_closed_and_no_graph()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.All(app.Dashboard.Cards, c =>
        {
            Assert.False(c.IsDetailOpen);
            Assert.Null(c.OpenDetail);
        });
    }

    [Fact]
    public void Opening_a_card_s_Detail_shows_its_main_graph()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("CPU");

        card.IsDetailOpen = true;

        Assert.Same(card.MainGraph, card.OpenDetail);
    }

    [Fact]
    public void Opening_one_card_s_Detail_leaves_the_others_closed()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Card("GPU").IsDetailOpen = true;

        Assert.All(app.Dashboard.Cards.Where(c => c.Title != "GPU"), c => Assert.False(c.IsDetailOpen));
    }

    [Fact]
    public void Closing_a_Detail_hides_its_graph_again()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("Disk");
        card.IsDetailOpen = true;

        card.IsDetailOpen = false;

        Assert.False(card.IsDetailOpen);
        Assert.Null(card.OpenDetail);
    }

    [Fact]
    public void Opening_a_Detail_notifies_the_view()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Card("RAM");
        var changed = new List<string?>();
        card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        card.IsDetailOpen = true;

        Assert.Contains(nameof(ComponentCardViewModel.IsDetailOpen), changed);
        Assert.Contains(nameof(ComponentCardViewModel.OpenDetail), changed);
    }

    [Theory]
    [InlineData("CPU", new[] { "Usage", "Temperature" })]
    [InlineData("RAM", new[] { "Usage" })]
    [InlineData("Network", new[] { "Download" })]
    public void The_Detail_s_table_lists_the_graphed_Metrics(string card, string[] metrics)
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(metrics, app.Card(card).MainGraph.Metrics.Select(m => m.Name));
    }

    [Fact]
    public void Which_Details_are_open_is_remembered_after_a_restart()
    {
        var store = new InMemorySettingsStore();
        var first = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        first.Card("CPU").IsDetailOpen = true;
        first.Card("Network").IsDetailOpen = true;
        first.Card("CPU").IsDetailOpen = false;

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Equal(["Network"], restarted.Dashboard.Cards.Where(c => c.IsDetailOpen).Select(c => c.Title));
        Assert.Same(restarted.Card("Network").MainGraph, restarted.Card("Network").OpenDetail);
    }

    [Fact]
    public void When_the_choice_cannot_be_saved_the_Detail_still_opens_for_this_session_and_the_error_is_logged()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        store.FailSave = true;

        app.Card("GPU").IsDetailOpen = true;

        Assert.True(app.Card("GPU").IsDetailOpen);
        Assert.False(store.Load().OpenDetails.Contains(Component.Gpu));
        Assert.Contains(app.ErrorLog.Errors, e => e.Exception is IOException);
    }
}
