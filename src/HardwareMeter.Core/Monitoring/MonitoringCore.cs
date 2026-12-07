using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Core.Monitoring;

/// <summary>The value of one Metric at one moment; <see cref="Value"/> is null when it can't be read.</summary>
public readonly record struct Reading(DateTimeOffset At, double? Value);

/// <summary>
/// On each Clock tick, reads a Sensor snapshot and maps it to one Reading per Metric in the catalogue.
/// </summary>
public sealed class MonitoringCore
{
    private readonly ISensorSource _sensors;
    private readonly IClock _clock;
    private IReadOnlyDictionary<Metric, Reading> _current = new Dictionary<Metric, Reading>();

    public MonitoringCore(ISensorSource sensors, IClock clock)
    {
        _sensors = sensors;
        _clock = clock;
        _clock.Ticked += (_, _) => Tick();
    }

    /// <summary>Raised after every tick, once all Readings are updated.</summary>
    public event EventHandler? Updated;

    /// <summary>The latest Reading of a Metric, or null before the first tick.</summary>
    public Reading? Current(Metric metric) => _current.TryGetValue(metric, out var reading) ? reading : null;

    private void Tick()
    {
        var at = _clock.Now;
        SensorSnapshot? snapshot;
        try
        {
            snapshot = _sensors.Read();
        }
        catch (Exception)
        {
            // A failed hardware read makes every Reading unavailable rather than leaving stale values.
            // The reason and error logging arrive with #5.
            snapshot = null;
        }

        _current = MetricCatalogue.All.ToDictionary(
            m => m,
            m => new Reading(at, snapshot is null ? null : SensorMapping.Map(m, snapshot)));
        Updated?.Invoke(this, EventArgs.Empty);
    }
}
