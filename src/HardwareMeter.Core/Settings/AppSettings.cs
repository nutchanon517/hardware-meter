using HardwareMeter.Core.Monitoring;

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

    /// <summary>The Component filter: the Components the Dashboard shows a card for; all five by default, never none.</summary>
    public ComponentSet ComponentFilter { get; init; } = ComponentSet.All;

    /// <summary>The one Component Compact shows in Overview, whether or not the Component filter shows it; CPU by default.</summary>
    public Component CompactComponent { get; init; } = Component.Cpu;

    /// <summary>The Warm and Hot Thresholds of the seven Metrics that have a Band; the spec's table by default.</summary>
    public Thresholds Thresholds { get; init; } = new();

    /// <summary>The Dashboard window's last size and position in physical pixels, or <c>null</c> before it was first shown.</summary>
    public PixelRect? DashboardBounds { get; init; }
}
