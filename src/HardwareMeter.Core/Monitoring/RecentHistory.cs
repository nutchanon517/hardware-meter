namespace HardwareMeter.Core.Monitoring;

/// <summary>
/// The last <see cref="Capacity"/> Readings of one Metric, oldest first: 10 minutes at one per second.
/// Older Readings are dropped, so memory stays flat however long the app runs. Unavailable Readings are
/// kept, so a graph shows a gap rather than inventing a value. In memory only.
/// </summary>
public sealed class RecentHistory
{
    public const int Capacity = 600;

    /// <summary>How far back Recent history goes, at one Reading per Clock tick.</summary>
    public static readonly TimeSpan Span = TimeSpan.FromSeconds(Capacity);

    private readonly Reading[] _readings = new Reading[Capacity];
    private int _start;
    private int _count;

    internal void Add(Reading reading)
    {
        if (_count < Capacity)
        {
            _readings[(_start + _count) % Capacity] = reading;
            _count++;
            return;
        }

        _readings[_start] = reading;
        _start = (_start + 1) % Capacity;
    }

    /// <summary>A copy, oldest first, that later Readings don't change.</summary>
    internal Reading[] Snapshot()
    {
        var copy = new Reading[_count];
        for (var i = 0; i < _count; i++)
            copy[i] = _readings[(_start + i) % Capacity];
        return copy;
    }
}
