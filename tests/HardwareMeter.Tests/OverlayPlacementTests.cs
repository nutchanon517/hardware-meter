using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class OverlayPlacementTests
{
    private static readonly Display Primary = new(@"\\.\DISPLAY1", IsPrimary: true, new PixelRect(0, 0, 1920, 1040));
    private static readonly Display Second = new(@"\\.\DISPLAY2", IsPrimary: false, new PixelRect(1920, -200, 2560, 1400));

    [Theory]
    [InlineData(OverlayCorner.TopLeft, 1932, -188)]
    [InlineData(OverlayCorner.TopRight, 4268, -188)]
    [InlineData(OverlayCorner.BottomLeft, 1932, 1100)]
    [InlineData(OverlayCorner.BottomRight, 4268, 1100)]
    public void The_Overlay_sits_in_its_corner_of_the_work_area_inset_by_the_margin(OverlayCorner corner, int x, int y)
    {
        var position = OverlayPlacement.Position(Second.WorkArea, corner, width: 200, height: 88, margin: 12);

        Assert.Equal((x, y), position);
    }

    [Fact]
    public void No_chosen_monitor_means_the_primary_monitor()
    {
        Assert.Equal(Primary, OverlayPlacement.Choose([Second, Primary], monitor: null));
    }

    [Fact]
    public void The_chosen_monitor_is_used_while_it_is_connected()
    {
        Assert.Equal(Second, OverlayPlacement.Choose([Primary, Second], @"\\.\DISPLAY2"));
    }

    [Fact]
    public void A_chosen_monitor_that_is_no_longer_connected_falls_back_to_the_primary_monitor()
    {
        Assert.Equal(Primary, OverlayPlacement.Choose([Primary, Second], @"\\.\DISPLAY3"));
    }
}
