using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class DashboardLayoutTests
{
    [Theory]
    // Compact sizes (under 380 wide or 200 tall) use Vertical until Compact is built.
    [InlineData(220, 100, Layout.Vertical)]
    [InlineData(379, 600, Layout.Vertical)]
    [InlineData(960, 199, Layout.Vertical)]
    [InlineData(420, 600, Layout.Vertical)]
    [InlineData(699, 300, Layout.Vertical)]
    [InlineData(699, 900, Layout.Vertical)]
    [InlineData(700, 200, Layout.Horizontal)]
    [InlineData(960, 280, Layout.Horizontal)]
    [InlineData(1920, 459, Layout.Horizontal)]
    [InlineData(700, 460, Layout.Full)]
    [InlineData(1100, 640, Layout.Full)]
    public void The_Layout_is_chosen_from_the_content_size_alone(double width, double height, Layout expected)
    {
        Assert.Equal(expected, DashboardLayout.For(width, height));
    }

    [Fact]
    public void The_Dashboard_starts_Horizontal_as_a_first_run_opens_at_about_960_by_280()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(Layout.Horizontal, app.Dashboard.Layout);
    }

    [Fact]
    public void Resizing_the_Dashboard_switches_its_Layout()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Dashboard.Resize(420, 600);
        Assert.Equal(Layout.Vertical, app.Dashboard.Layout);

        app.Dashboard.Resize(1100, 640);
        Assert.Equal(Layout.Full, app.Dashboard.Layout);
    }

    [Fact]
    public void Resizing_within_one_Layout_doesn_t_announce_a_Layout_change()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.Resize(960, 280);
        var changed = new List<string?>();
        app.Dashboard.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        app.Dashboard.Resize(960, 280);
        app.Dashboard.Resize(1000, 300);

        Assert.DoesNotContain(nameof(DashboardViewModel.Layout), changed);
    }

    [Theory]
    [InlineData(800, 5, 176)]
    [InlineData(2400, 5, 320)]
    [InlineData(960, 2, 320)]
    public void Horizontal_cards_share_the_row_but_stay_between_176_and_320_wide(double width, int shown, double expected)
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        foreach (var toggle in app.Dashboard.Filter.Skip(shown))
            toggle.IsSelected = false;

        app.Dashboard.Resize(width, 280);

        Assert.Equal(expected, app.Dashboard.CardWidth);
    }

    [Fact]
    public void A_Horizontal_card_widens_when_others_are_filtered_out()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Dashboard.Resize(1300, 280);
        var five = app.Dashboard.CardWidth;

        app.Toggle("Network").IsSelected = false;

        Assert.True(app.Dashboard.CardWidth > five);
    }

    [Theory]
    [InlineData(700, 2)]
    [InlineData(1100, 3)]
    [InlineData(2560, 3)]
    public void Full_lays_the_cards_out_in_two_or_three_columns(double width, int columns)
    {
        var (actual, cardWidth) = DashboardLayout.Arrange(Layout.Full, width, cards: 5);

        Assert.Equal(columns, actual);
        // The columns and the gaps between them fit inside the window, beside the scroll bar.
        Assert.True(columns * cardWidth + (columns - 1) * DashboardLayout.Gap
            <= width - 2 * DashboardLayout.Padding - DashboardLayout.ScrollBar);
    }

    [Fact]
    public void A_first_run_s_five_Horizontal_cards_fit_its_row_without_scrolling()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.True(5 * app.Dashboard.CardWidth + 4 * DashboardLayout.Gap
            <= DashboardLayout.FirstRunWidth - 2 * DashboardLayout.Padding);
    }

    [Fact]
    public void Vertical_cards_take_the_whole_width()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Dashboard.Resize(420, 600);

        Assert.True(double.IsNaN(app.Dashboard.CardWidth));
    }
}
