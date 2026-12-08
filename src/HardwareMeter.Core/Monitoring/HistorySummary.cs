namespace HardwareMeter.Core.Monitoring;

/// <summary>The lowest, average and highest value of a Metric over its Recent history.</summary>
public readonly record struct HistorySummary(double Min, double Average, double Max)
{
    /// <summary>
    /// Summarises the Readings that have a value; gaps are left out, not counted as zero. Null when no Reading
    /// has a value.
    /// </summary>
    public static HistorySummary? Of(IReadOnlyList<Reading> history)
    {
        double min = double.PositiveInfinity, max = double.NegativeInfinity, sum = 0;
        var count = 0;
        foreach (var reading in history)
        {
            if (reading.Value is not { } value)
                continue;
            min = Math.Min(min, value);
            max = Math.Max(max, value);
            sum += value;
            count++;
        }

        return count == 0 ? null : new HistorySummary(min, sum / count, max);
    }
}
