using HardwareMeter.Core.Monitoring;

namespace HardwareMeter.Core.ViewModels;

/// <summary>
/// What hovering a graph in Focus shows: how long ago the point under the mouse was, for example "2:15 ago", and
/// each line's value there, in the graph's order.
/// </summary>
public sealed record GraphHover(string Time, IReadOnlyList<string> Values)
{
    /// <summary>
    /// The Readings nearest to <paramref name="secondsAgo"/> before the latest Reading, as the graph's time axis
    /// counts. Null before the first Reading or further back than the Recent history goes.
    /// </summary>
    public static GraphHover? At(IReadOnlyList<MetricViewModel> lines, double secondsAgo)
    {
        // Each History is read once: a tick may replace it meanwhile.
        var histories = lines.Select(l => l.History).ToArray();
        var withReadings = histories.Where(h => h.Count > 0).ToArray();
        if (withReadings.Length == 0)
            return null;

        var latest = withReadings.Max(h => h[^1].At);
        var earliest = withReadings.Min(h => h[0].At);
        var at = latest - TimeSpan.FromSeconds(secondsAgo);
        // Half a tick of slack, so the oldest Reading can still be hovered at its own point.
        if (at < earliest - TimeSpan.FromSeconds(0.5))
            return null;

        var nearest = histories.Select(h => Nearest(h, at)).ToArray();
        // Some line has Readings (checked above), so some line has a nearest one.
        var shown = nearest.First(r => r is not null)!.Value;
        var ago = TimeSpan.FromSeconds(Math.Round((latest - shown.At).TotalSeconds));
        var time = ago == TimeSpan.Zero ? "now" : $"{(int)ago.TotalMinutes}:{ago.Seconds:00} ago";

        var values = lines
            .Select((line, i) => nearest[i] is { Value: { } value } ? line.Metric.Format(value) : Metric.Unavailable)
            .ToArray();
        return new GraphHover(time, values);
    }

    private static Reading? Nearest(IReadOnlyList<Reading> history, DateTimeOffset at)
    {
        if (history.Count == 0)
            return null;

        // Oldest first: a binary search finds the first Reading at or after the point, then the closer neighbour.
        int low = 0, high = history.Count - 1;
        while (low < high)
        {
            var mid = (low + high) / 2;
            if (history[mid].At < at)
                low = mid + 1;
            else
                high = mid;
        }

        if (low > 0 && at - history[low - 1].At < history[low].At - at)
            return history[low - 1];
        return history[low];
    }
}
