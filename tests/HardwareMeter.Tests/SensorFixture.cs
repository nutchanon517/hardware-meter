using System.Text.Json;
using System.Text.Json.Serialization;
using HardwareMeter.Core.Sensors;

namespace HardwareMeter.Tests;

/// <summary>
/// Loads the real-Sensor dumps captured on this PC by the #3 prototype (see prototype/FINDINGS.md).
/// </summary>
internal static class SensorFixture
{
    /// <summary>Elevated with PawnIO 2.2.0: the app's normal state.</summary>
    public static FakeSensorSource ElevatedWithPawnIo() => Load("3-elevated-pawnio.json");

    /// <summary>Elevated without PawnIO: CPU temperature, clock and power have no value.</summary>
    public static FakeSensorSource ElevatedWithoutPawnIo() => Load("2-elevated-no-pawnio.json");

    // The dumps don't record these; they were checked on this PC (prototype/FINDINGS.md): Windows is on the
    // only disk, and the only physical adapter that is up is "Ethernet 5" (Tailscale is a tunnel over it).
    private const string SystemDisk = "/nvme/0";
    private static readonly string[] ActiveNetworkAdapters = ["Ethernet 5"];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        // The dumps contain NaN for disconnected network adapters.
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    private static FakeSensorSource Load(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
        var dump = JsonSerializer.Deserialize<Dump>(File.ReadAllText(path), Options)
                   ?? throw new InvalidOperationException($"Empty fixture {fileName}.");
        var sensors = dump.Sensors.Select(s =>
            new Sensor(s.HardwareType, s.HardwareName, s.HardwareIdentifier, s.SensorType, s.SensorName, s.Identifier, s.Value));
        var source = new FakeSensorSource(sensors, dump.PawnIoInstalled) { SystemDisk = SystemDisk };
        foreach (var adapter in ActiveNetworkAdapters)
            source.ActiveNetworkAdapters.Add(source.HardwareIdentifierOf(adapter));
        return source;
    }

    private sealed record Dump(bool PawnIoInstalled, List<DumpedSensor> Sensors);

    private sealed record DumpedSensor(
        string HardwareType,
        string HardwareName,
        string HardwareIdentifier,
        string SensorType,
        string SensorName,
        string Identifier,
        float? Value);
}
