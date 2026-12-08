namespace HardwareMeter.Core.ViewModels;

/// <summary>
/// Where one of Focus's sections sits in its three-column grid: a fixed-width left column, a middle column that
/// takes the rest and a fixed-width right column. A section's <see cref="Width"/> sets its column's width;
/// <see cref="double.NaN"/> lets it fill the column.
/// </summary>
public readonly record struct FocusSection(int Row, int Column, int ColumnSpan = 1, int RowSpan = 1, double Width = double.NaN);

/// <summary>
/// How Focus arranges its sections for a Layout: the current values ("Now"), the main graph, the min / average /
/// max table and the graph for every Metric. Vertical stacks them; Horizontal puts the first three side by side over
/// a sideways row of graphs; Full puts the values over the table beside a tall main graph, over a grid of graphs.
/// </summary>
/// <param name="GraphColumns">How many columns the graph for every Metric fills, unless they sit in a row.</param>
/// <param name="GraphsInARow">Whether those graphs sit in one sideways row, scrolling when they don't fit.</param>
public sealed record FocusArrangement(
    FocusSection Now,
    FocusSection MainGraph,
    FocusSection Table,
    FocusSection Graphs,
    double MainGraphHeight,
    int GraphColumns,
    bool GraphsInARow = false)
{
    /// <summary>The grid's columns.</summary>
    public const int Left = 0, Middle = 1, Right = 2;

    /// <summary>The fixed widths of the side columns.</summary>
    public const double HorizontalValues = 220, HorizontalTable = 260, FullSide = 280;

    // A section's own padding, the gap between graphs, and a Full graph's narrowest.
    private const double SectionPadding = 14, GraphGap = 14, MinGridGraph = 260;

    /// <summary>The arrangement for this Layout and content width, in device-independent pixels.</summary>
    public static FocusArrangement For(Layout layout, double width) => layout switch
    {
        Layout.Horizontal => new(
            Now: new(0, Left, Width: HorizontalValues),
            MainGraph: new(0, Middle),
            Table: new(0, Right, Width: HorizontalTable),
            Graphs: new(1, Left, ColumnSpan: 3),
            MainGraphHeight: 190,
            GraphColumns: 1,
            GraphsInARow: true),
        Layout.Full => new(
            Now: new(0, Left, Width: FullSide),
            MainGraph: new(0, Middle, ColumnSpan: 2, RowSpan: 2),
            Table: new(1, Left, Width: FullSide),
            Graphs: new(2, Left, ColumnSpan: 3),
            MainGraphHeight: 320,
            GraphColumns: GridColumns(width)),
        _ => new(
            Now: new(0, Middle),
            MainGraph: new(1, Middle),
            Table: new(2, Middle),
            Graphs: new(3, Middle),
            MainGraphHeight: 200,
            GraphColumns: 1),
    };

    // As many graphs of at least MinGridGraph as fit in the Graphs section, beside the window's scroll bar.
    private static int GridColumns(double width)
    {
        var room = width - 2 * DashboardLayout.Padding - DashboardLayout.ScrollBar - 2 * SectionPadding;
        return Math.Max(1, (int)((room + GraphGap) / (MinGridGraph + GraphGap)));
    }
}
