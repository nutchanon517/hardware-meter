namespace HardwareMeter.Core.Settings;

/// <summary>The screen corner the Overlay is pinned to.</summary>
public enum OverlayCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>The user's settings, with the spec's defaults.</summary>
public sealed record AppSettings
{
    public string OverlayHotkey { get; init; } = "Ctrl+Shift+O";

    public OverlayCorner OverlayCorner { get; init; } = OverlayCorner.TopRight;

    /// <summary>The Overlay's monitor by device name, or <c>null</c> for the primary monitor.</summary>
    public string? OverlayMonitor { get; init; }

    public bool OverlayVisible { get; init; }

    public bool StartWithWindows { get; init; }

    /// <summary>The Components whose card shows its Detail on the Dashboard; none by default.</summary>
    public ComponentSet OpenDetails { get; init; } = ComponentSet.Empty;
}
