// Throwaway prototype for issue #3: dump every Sensor LibreHardwareMonitorLib reports on this PC.
// Usage: SensorDump <output.json> [label]
using System.Security.Principal;
using System.Text.Json;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;

string outPath = args.Length > 0 ? args[0] : "sensors.json";
string label = args.Length > 1 ? args[1] : "unlabelled";

bool elevated = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
bool pawnIoInstalled = SafeGet(() => PawnIo.IsInstalled);
string? pawnIoVersion = SafeGet(() => PawnIo.Version?.ToString());

var computer = new Computer
{
    IsCpuEnabled = true,
    IsGpuEnabled = true,
    IsMemoryEnabled = true,
    IsStorageEnabled = true,
    IsNetworkEnabled = true,
    IsMotherboardEnabled = true,
    IsControllerEnabled = true,
    IsPsuEnabled = true,
    IsBatteryEnabled = true,
};

computer.Open();

// Load and throughput Sensors need two updates a second apart to produce a value.
UpdateAll(computer);
Thread.Sleep(1000);
UpdateAll(computer);

var sensors = new List<object>();
foreach (IHardware hardware in computer.Hardware)
    Collect(hardware, parent: null, sensors);

var dump = new
{
    label,
    capturedAt = DateTimeOffset.Now,
    elevated,
    pawnIoInstalled,
    pawnIoVersion,
    sensorCount = sensors.Count,
    sensors,
};

File.WriteAllText(outPath, JsonSerializer.Serialize(dump, new JsonSerializerOptions
{
    WriteIndented = true,
    // Some Sensors report NaN/Infinity; keep them visible as evidence.
    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
}));
// Full LHM report: contains motherboard serials and SMBIOS data, so it is gitignored.
File.WriteAllText(Path.ChangeExtension(outPath, ".report.txt"), computer.GetReport());
computer.Close();

Console.WriteLine($"{label}: elevated={elevated} pawnIo={pawnIoInstalled} ({pawnIoVersion}) sensors={sensors.Count} -> {outPath}");
return 0;

static void UpdateAll(Computer computer)
{
    foreach (IHardware hardware in computer.Hardware)
    {
        hardware.Update();
        foreach (IHardware sub in hardware.SubHardware)
            sub.Update();
    }
}

static void Collect(IHardware hardware, IHardware? parent, List<object> into)
{
    foreach (ISensor sensor in hardware.Sensors)
    {
        into.Add(new
        {
            hardwareType = hardware.HardwareType.ToString(),
            hardwareName = hardware.Name,
            hardwareIdentifier = hardware.Identifier.ToString(),
            parentHardwareName = parent?.Name,
            sensorType = sensor.SensorType.ToString(),
            sensorName = sensor.Name,
            identifier = sensor.Identifier.ToString(),
            value = sensor.Value,
        });
    }

    foreach (IHardware sub in hardware.SubHardware)
        Collect(sub, hardware, into);
}

static T? SafeGet<T>(Func<T> get)
{
    try { return get(); }
    catch (Exception e) { Console.Error.WriteLine($"warn: {e.GetType().Name}: {e.Message}"); return default; }
}
