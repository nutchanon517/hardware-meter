using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardFilterTests
{
    [Fact]
    public void A_first_run_shows_all_five_Components()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["CPU", "GPU", "RAM", "Disk", "Network"], app.Dashboard.Filter.Select(t => t.Title));
        Assert.All(app.Dashboard.Filter, t => Assert.True(t.IsSelected));
        Assert.Equal(["CPU", "GPU", "RAM", "Disk", "Network"], app.Dashboard.ShownCards.Select(c => c.Title));
    }

    [Fact]
    public void Turning_a_Component_off_hides_its_card_at_once()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        var changed = new List<string?>();
        app.Dashboard.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Toggle("Network").IsSelected = false;

        Assert.False(app.Toggle("Network").IsSelected);
        Assert.Equal(["CPU", "GPU", "RAM", "Disk"], app.Dashboard.ShownCards.Select(c => c.Title));
        Assert.Contains(nameof(DashboardViewModel.ShownCards), changed);
    }

    [Fact]
    public void Turning_a_Component_back_on_shows_its_card_in_its_place()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Toggle("GPU").IsSelected = false;
        app.Toggle("Disk").IsSelected = false;

        app.Toggle("GPU").IsSelected = true;

        Assert.Equal(["CPU", "GPU", "RAM", "Network"], app.Dashboard.ShownCards.Select(c => c.Title));
    }

    [Fact]
    public void Filtering_down_to_one_Component_shows_the_Overview_with_that_one_card()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        foreach (var title in new[] { "CPU", "GPU", "Disk", "Network" })
            app.Toggle(title).IsSelected = false;

        Assert.Equal(["RAM"], app.Dashboard.ShownCards.Select(c => c.Title));
    }

    [Fact]
    public void The_last_selected_Component_can_t_be_turned_off()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        foreach (var title in new[] { "CPU", "GPU", "Disk", "Network" })
            app.Toggle(title).IsSelected = false;
        var changed = new List<string?>();
        app.Toggle("RAM").PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Toggle("RAM").IsSelected = false;

        Assert.True(app.Toggle("RAM").IsSelected);
        Assert.Equal(["RAM"], app.Dashboard.ShownCards.Select(c => c.Title));
        Assert.Equal(["Ram"], store.Load().ComponentFilter.Select(c => c.ToString()));
        // The toolbar's button, which the click already turned off, is told to show it on again.
        Assert.Contains(nameof(ComponentToggleViewModel.IsSelected), changed);
    }

    [Fact]
    public void The_filter_is_remembered_after_a_restart()
    {
        var store = new InMemorySettingsStore();
        var first = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        first.Toggle("Network").IsSelected = false;
        first.Toggle("Disk").IsSelected = false;

        var restarted = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        Assert.Equal(["CPU", "GPU", "RAM"], restarted.Dashboard.ShownCards.Select(c => c.Title));
        Assert.False(restarted.Toggle("Network").IsSelected);
    }

    [Fact]
    public void When_the_filter_cannot_be_saved_it_still_applies_for_this_session_and_the_error_is_logged()
    {
        var store = new InMemorySettingsStore();
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);
        store.FailSave = true;

        app.Toggle("GPU").IsSelected = false;

        Assert.DoesNotContain(app.Dashboard.ShownCards, c => c.Title == "GPU");
        Assert.Contains(Component.Gpu, store.Load().ComponentFilter);
        Assert.Contains(app.ErrorLog.Errors, e => e.Exception is IOException);
    }
}
