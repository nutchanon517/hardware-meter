using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Tests;

/// <summary>A Sensor source that returns a scripted snapshot, starting from a real-Sensor fixture.</summary>
internal sealed class FakeSensorSource(IEnumerable<Sensor> sensors, bool pawnIoInstalled) : ISensorSource
{
    private readonly List<Sensor> _sensors = sensors.ToList();

    public bool PawnIoInstalled { get; set; } = pawnIoInstalled;

    private bool _failNextRead;

    public SensorSnapshot Read()
    {
        if (_failNextRead)
        {
            _failNextRead = false;
            throw new InvalidOperationException("Scripted Sensor source failure.");
        }

        return new(_sensors.ToArray(), PawnIoInstalled);
    }

    /// <summary>Makes the next <see cref="Read"/> throw, as a real hardware read can.</summary>
    public void FailNextRead() => _failNextRead = true;

    /// <summary>Sets the value of every Sensor matching hardware type, Sensor type and name.</summary>
    public void Set(string hardwareType, string sensorType, string name, float? value)
    {
        var matches = Matching(hardwareType, sensorType, name);
        if (matches.Count == 0)
            throw new InvalidOperationException($"No {hardwareType}/{sensorType}/{name} Sensor in the snapshot.");
        foreach (var index in matches)
            _sensors[index] = _sensors[index] with { Value = value };
    }

    /// <summary>Removes every Sensor matching hardware type, Sensor type and name.</summary>
    public void Remove(string hardwareType, string sensorType, string name) =>
        _sensors.RemoveAll(s => s.Is(hardwareType, sensorType, name));

    /// <summary>Removes every Sensor of a hardware type, as when that Component is absent, and returns them.</summary>
    public IReadOnlyList<Sensor> RemoveHardware(string hardwareType)
    {
        var removed = _sensors.Where(s => s.HardwareType == hardwareType).ToList();
        _sensors.RemoveAll(removed.Contains);
        return removed;
    }

    /// <summary>Returns the single Sensor matching hardware type, Sensor type and name.</summary>
    public Sensor Get(string hardwareType, string sensorType, string name) =>
        _sensors.Single(s => s.Is(hardwareType, sensorType, name));

    /// <summary>Adds a Sensor, as when hardware reappears.</summary>
    public void Add(Sensor sensor) => _sensors.Add(sensor);

    private List<int> Matching(string hardwareType, string sensorType, string name) =>
        Enumerable.Range(0, _sensors.Count).Where(i => _sensors[i].Is(hardwareType, sensorType, name)).ToList();
}
