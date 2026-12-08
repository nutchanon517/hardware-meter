using HardwareMeter.Core.Settings;

namespace HardwareMeter.Core.ViewModels;

/// <summary>Where the Dashboard window opens, given where it was left and the monitors connected now.</summary>
public static class DashboardPlacement
{
    /// <summary>How much of the window, in physical pixels each way, must be on a monitor for it to stay where it was left.</summary>
    public const int MinVisible = 50;

    /// <summary>
    /// The remembered bounds while enough of them is on a connected monitor's work area to grab the window; otherwise
    /// the same size, shrunk to fit if needed, centred on the primary monitor. Null when nothing is remembered.
    /// </summary>
    public static PixelRect? Restore(PixelRect? saved, IReadOnlyList<Display> displays)
    {
        if (saved is not { Width: > 0, Height: > 0 } bounds)
            return null;
        if (displays.Count == 0 || displays.Any(d => Overlaps(d.WorkArea, bounds)))
            return bounds;

        var work = (displays.FirstOrDefault(d => d.IsPrimary) ?? displays[0]).WorkArea;
        var width = Math.Min(bounds.Width, work.Width);
        var height = Math.Min(bounds.Height, work.Height);
        return new PixelRect(
            work.Left + (work.Width - width) / 2, work.Top + (work.Height - height) / 2, width, height);
    }

    private static bool Overlaps(PixelRect a, PixelRect b) =>
        Math.Min(a.Left + a.Width, b.Left + b.Width) - Math.Max(a.Left, b.Left) >= MinVisible
        && Math.Min(a.Top + a.Height, b.Top + b.Height) - Math.Max(a.Top, b.Top) >= MinVisible;
}
