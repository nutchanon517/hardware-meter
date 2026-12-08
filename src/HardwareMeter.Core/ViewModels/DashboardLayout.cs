namespace HardwareMeter.Core.ViewModels;

/// <summary>How the Dashboard arranges its content for the window's current size.</summary>
public enum Layout
{
    /// <summary>Cards in one column.</summary>
    Vertical,

    /// <summary>Cards in one row, scrolling sideways when they don't fit.</summary>
    Horizontal,

    /// <summary>Cards in a grid of two or three columns.</summary>
    Full,

    /// <summary>A single Component: the Compact Component in Overview, the focused one in Focus.</summary>
    Compact,
}

/// <summary>Picks the Dashboard's Layout from its content size (title bar excluded), in device-independent pixels.</summary>
public static class DashboardLayout
{
    /// <summary>Below this width or this height the window is Compact.</summary>
    public const double CompactWidth = 380, CompactHeight = 200;

    /// <summary>Narrower than this is Vertical.</summary>
    public const double VerticalWidth = 700;

    /// <summary>Wide enough for more than Vertical but shorter than this is Horizontal; taller is Full.</summary>
    public const double HorizontalHeight = 460;

    /// <summary>A first run's content size, which is Horizontal.</summary>
    public const double FirstRunWidth = 960, FirstRunHeight = 280;

    /// <summary>
    /// The space around the cards, between them, and kept for a vertical scroll bar in Full so it never pushes a card
    /// into a new row.
    /// </summary>
    public const double Padding = 12, Gap = 10, ScrollBar = 10;

    /// <summary>A Horizontal card's narrowest and widest; five of the narrowest fill a first run's row without scrolling.</summary>
    public const double MinRowCard = 176, MaxRowCard = 320;

    /// <summary>A Full card's narrowest: the grid has as many columns as fit, but two to three.</summary>
    public const double MinGridCard = 250;

    /// <summary>The Layout for this content size. It depends on the size alone, so a window kept at one size never flickers between two.</summary>
    public static Layout For(double width, double height)
    {
        if (width < CompactWidth || height < CompactHeight)
            return Layout.Compact;
        if (width < VerticalWidth)
            return Layout.Vertical;
        return height < HorizontalHeight ? Layout.Horizontal : Layout.Full;
    }

    /// <summary>
    /// How many cards sit side by side and how wide each one is, for this Layout, content width and number of shown
    /// cards. A Vertical or Compact card's width is <see cref="double.NaN"/>: it takes the whole width.
    /// </summary>
    public static (int Columns, double CardWidth) Arrange(Layout layout, double width, int cards)
    {
        var room = Math.Max(0, width - 2 * Padding);
        switch (layout)
        {
            case Layout.Horizontal:
                var share = (room - Gap * (cards - 1)) / cards;
                return (cards, Math.Floor(Math.Clamp(share, MinRowCard, MaxRowCard)));
            case Layout.Full:
                room = Math.Max(0, room - ScrollBar);
                var columns = Math.Clamp((int)((room + Gap) / (MinGridCard + Gap)), 2, 3);
                return (columns, Math.Floor((room - Gap * (columns - 1)) / columns));
            default:
                return (1, double.NaN);
        }
    }
}
