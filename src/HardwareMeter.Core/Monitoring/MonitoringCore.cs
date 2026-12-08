using HardwareMeter.Core.Logging;
using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Core.Monitoring;

/// <summary>
/// The value of one Metric at one moment. When it can't be read, <see cref="Value"/> is null and
/// <see cref="Reason"/> says why. A used/total Metric such as VRAM also has a <see cref="Total"/>.
/// </summary>
public readonly record struct Reading(DateTimeOffset At, double? Value, Unavailability? Reason = null)
{
    public double? Total { get; init; }
}

/// <summary>
/// On each Clock tick, reads a Sensor snapshot and maps it to one Reading per Metric in the catalogue.
/// Metrics are re-read every tick, so one that becomes readable again shows values without a restart.
/// </summary>
public sealed class MonitoringCore
{
    private readonly ISensorSource _sensors;
    private readonly IClock _clock;
    private readonly IErrorLog _log;
    private IReadOnlyDictionary<Metric, Reading> _current = new Dictionary<Metric, Reading>();
    private readonly Dictionary<Metric, RecentHistory> _history = MetricCatalogue.All.ToDictionary(m => m, _ => new RecentHistory());
    private IReadOnlyDictionary<Metric, IReadOnlyList<Reading>> _historySnapshots = new Dictionary<Metric, IReadOnlyList<Reading>>();

    public MonitoringCore(ISensorSource sensors, IClock clock, IErrorLog log)
    {
        _sensors = sensors;
        _clock = clock;
        _log = log;
        _clock.Ticked += (_, _) => Tick();
    }

    /// <summary>Raised after every tick, once all Readings are updated.</summary>
    public event EventHandler? Updated;

    /// <summary>The latest Reading of a Metric, or null before the first tick.</summary>
    public Reading? Current(Metric metric) => _current.TryGetValue(metric, out var reading) ? reading : null;

    /// <summary>
    /// A Metric's Recent history as of the latest tick, oldest first: at most the last 600 Readings, with
    /// unavailable ones kept as gaps. Empty before the first tick. Later ticks don't change it.
    /// </summary>
    public IReadOnlyList<Reading> History(Metric metric) =>
        _historySnapshots.TryGetValue(metric, out var history) ? history : [];

    private void Tick()
    {
        var at = _clock.Now;
        SensorSnapshot? snapshot;
        Exception? readError = null;
        try
        {
            snapshot = _sensors.Read();
        }
        catch (Exception e)
        {
            // A failed hardware read makes every Reading unavailable rather than leaving stale values.
            snapshot = null;
            readError = e;
        }

        var previous = _current;
        _current = MetricCatalogue.All.ToDictionary(
            m => m,
            m => snapshot is null ? new Reading(at, null, Unavailability.ReadFailed) : SensorMapping.Map(m, snapshot, at));

        foreach (var (metric, reading) in _current)
            _history[metric].Add(reading);
        _historySnapshots = _history.ToDictionary(h => h.Key, h => (IReadOnlyList<Reading>)h.Value.Snapshot());

        LogNewErrors(previous, readError);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    // Errors are logged when they start, not on every tick, so a lasting failure doesn't flood the log.
    private void LogNewErrors(IReadOnlyDictionary<Metric, Reading> previous, Exception? readError)
    {
        foreach (var (metric, reading) in _current)
        {
            if (reading.Reason is not { } reason || !IsError(reason))
                continue;
            if (previous.TryGetValue(metric, out var before) && before.Reason == reason)
                continue;

            if (reason == Unavailability.ReadFailed)
            {
                // Without an exception here, part of a read failed inside the Sensor source, which logged it.
                if (readError is null)
                    continue;

                _log.Error("Reading the Sensors failed.", readError);
                return; // Every Metric fails together; one entry is enough.
            }

            _log.Error($"{MetricCatalogue.DisplayName(metric.Component)} {metric.DisplayName}: {reason.Describe()}.");
        }
    }

    private static bool IsError(Unavailability reason) =>
        reason is Unavailability.PawnIoFailedToLoad or Unavailability.ReadFailed;
}
