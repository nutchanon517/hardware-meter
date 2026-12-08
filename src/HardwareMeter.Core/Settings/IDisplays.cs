namespace HardwareMeter.Core.Settings;

/// <summary>A rectangle on the virtual screen, in physical pixels.</summary>
public readonly record struct PixelRect(int Left, int Top, int Width, int Height);

/// <summary>A connected monitor: its device name (for example <c>\.\DISPLAY1</c>) and its work area.</summary>
public sealed record Display(string DeviceName, bool IsPrimary, PixelRect WorkArea);

/// <summary>The monitors connected right now.</summary>
public interface IDisplays
{
    /// <summary>Every connected monitor, read afresh on each call, as monitors come and go.</summary>
    IReadOnlyList<Display> All();
}
