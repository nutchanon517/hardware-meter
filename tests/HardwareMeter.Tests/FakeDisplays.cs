using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

/// <summary>Stands in for the connected monitors: two side by side, the first one primary.</summary>
internal sealed class FakeDisplays : IDisplays
{
    public List<Display> Connected { get; } =
    [
        new(@"\\.\DISPLAY1", IsPrimary: true, new PixelRect(0, 0, 1920, 1040)),
        new(@"\\.\DISPLAY2", IsPrimary: false, new PixelRect(1920, 0, 2560, 1400)),
    ];

    public IReadOnlyList<Display> All() => Connected;
}
