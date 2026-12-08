using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardCompactTests
{
    [Theory]
    [InlineData(Component.Cpu, new[] { "Usage", "Temperature" })]
    [InlineData(Component.Gpu, new[] { "Usage", "Temperature" })]
    [InlineData(Component.Disk, new[] { "Read", "Temperature" })]
    [InlineData(Component.Ram, new[] { "Used", "Usage" })]
    [InlineData(Component.Network, new[] { "Download", "Upload" })]
    public void Compact_shows_each_Component_s_key_Metrics(Component component, string[] names)
    {
        Assert.Equal(names, MetricCatalogue.Key(component).Select(m => m.DisplayName));

        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var card = app.Dashboard.Cards.Single(c => c.Component == component);
        Assert.Equal(names, card.KeyMetrics.Select(m => m.Name));
        Assert.All(card.KeyMetrics, m => Assert.Contains(m, card.Metrics));
    }

    [Fact]
    public void The_Compact_Component_is_CPU_until_the_user_picks_one()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal("CPU", app.Dashboard.CompactCard.Title);
    }

    [Fact]
    public void A_Component_the_filter_hides_can_still_be_picked_as_the_Compact_Component()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Toggle("GPU").IsSelected = false;

        // The dropdown lists every card, not only the shown ones.
        Assert.Equal(["CPU", "GPU", "RAM", "Disk", "Network"], app.Dashboard.Cards.Select(c => c.Title));
        app.Dashboard.CompactCard = app.Card("GPU");
        Assert.Same(app.Card("GPU"), app.Dashboard.CompactCard);
    }

    [Fact]
    public void Picking_a_Compact_Component_shows_it_at_once()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var changed = new List<string?>();
        app.Dashboard.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Dashboard.CompactCard = app.Card("Network");

        Assert.Same(app.Card("Network"), app.Dashboard.CompactCard);
        Assert.Contains(nameof(DashboardViewModel.CompactCard), changed);
    }

    [Fact]
    public void The_Compact_Component_is_remembered_after_a_restart()
    {
        var store = new InMemorySettingsStore();
        var first = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        first.Dashboard.CompactCard = first.Card("RAM");

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Equal("RAM", restarted.Dashboard.CompactCard.Title);
    }

    [Fact]
    public void The_Compact_Component_is_shown_even_when_the_filter_hides_it()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.CompactCard = app.Card("Disk");

        app.Toggle("Disk").IsSelected = false;

        Assert.DoesNotContain(app.Card("Disk"), app.Dashboard.ShownCards);
        Assert.Same(app.Card("Disk"), app.Dashboard.CompactCard);
    }

    [Fact]
    public void When_the_Compact_Component_cannot_be_saved_it_still_applies_for_this_session_and_the_error_is_logged()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        store.FailSave = true;

        app.Dashboard.CompactCard = app.Card("GPU");

        Assert.Same(app.Card("GPU"), app.Dashboard.CompactCard);
        Assert.Equal(Component.Cpu, store.Load().CompactComponent);
        Assert.Contains(app.ErrorLog.Errors, e => e.Exception is IOException);
    }

    [Fact]
    public void Shrinking_below_the_threshold_switches_to_Compact_in_Overview_and_in_Focus()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Dashboard.Resize(300, 150);
        Assert.Equal(Layout.Compact, app.Dashboard.Layout);

        app.Dashboard.Open(app.Dashboard.CompactCard);
        Assert.Equal(Layout.Compact, app.Dashboard.Layout);
        Assert.Equal("CPU", app.Dashboard.Focus!.Title);

        app.Dashboard.Resize(960, 280);
        Assert.Equal(Layout.Horizontal, app.Dashboard.Layout);
    }

    [Fact]
    public void Opening_the_Compact_Component_shows_it_in_Focus()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.Resize(300, 150);
        app.Dashboard.CompactCard = app.Card("Network");

        app.Dashboard.Open(app.Dashboard.CompactCard);

        Assert.Equal("Network", app.Dashboard.Focus!.Title);
    }
}
