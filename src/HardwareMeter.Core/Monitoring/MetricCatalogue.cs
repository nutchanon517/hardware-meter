using System.Globalization;

namespace HardwareMeter.Core.Monitoring;

/// <summary>A physical part of the PC that the app monitors.</summary>
public enum Component
{
    Cpu,
    Gpu,
    Ram,
    Disk,
    Network,
}

/// <summary>One named, stable quantity the user sees for a Component.</summary>
public sealed record Metric(Component Component, string DisplayName, string Unit, string NumberFormat)
{
    /// <summary>What a Metric shows when it has no value.</summary>
    public const string Unavailable = "—";

    /// <summary>Formats a Reading of this Metric for display, or "—" when it is missing or has no value.</summary>
    public string Format(Reading? reading) =>
        reading is { Value: { } value } r ? Format(value, r.Total) : Unavailable;

    /// <summary>
    /// Formats a value for display, for example "0.8 %" or "57 °C", or with its total for a used/total
    /// Metric, for example "7.7 / 11.9 GB".
    /// </summary>
    public string Format(double value, double? total = null) => total is { } t
        ? $"{Number(value)} / {Number(t)} {Unit}"
        : $"{Number(value)} {Unit}";

    private string Number(double value) => value.ToString(NumberFormat, CultureInfo.InvariantCulture);
}

/// <summary>The fixed, ordered list of Metrics: the single source of truth for what the user sees.</summary>
public static class MetricCatalogue
{
    public static readonly Metric CpuUsage = new(Component.Cpu, "Usage", "%", "0.0");
    public static readonly Metric CpuPackageTemperature = new(Component.Cpu, "Temperature", "°C", "0");
    public static readonly Metric CpuClock = new(Component.Cpu, "Clock", "GHz", "0.00");
    public static readonly Metric CpuPower = new(Component.Cpu, "Power", "W", "0");

    public static readonly Metric GpuUsage = new(Component.Gpu, "Usage", "%", "0");
    public static readonly Metric GpuCoreTemperature = new(Component.Gpu, "Temperature", "°C", "0");
    public static readonly Metric GpuMemoryJunctionTemperature = new(Component.Gpu, "Memory temperature", "°C", "0");
    public static readonly Metric GpuVram = new(Component.Gpu, "VRAM", "GB", "0.0");
    public static readonly Metric GpuPower = new(Component.Gpu, "Power", "W", "0");

    public static readonly Metric RamUsed = new(Component.Ram, "Used", "GB", "0.0");
    public static readonly Metric RamUsage = new(Component.Ram, "Usage", "%", "0");

    public static readonly Metric DiskSpace = new(Component.Disk, "Space", "GB", "0");
    public static readonly Metric DiskRead = new(Component.Disk, "Read", "MB/s", "0.0");
    public static readonly Metric DiskWrite = new(Component.Disk, "Write", "MB/s", "0.0");
    public static readonly Metric DiskTemperature = new(Component.Disk, "Temperature", "°C", "0");

    public static readonly Metric NetworkDownload = new(Component.Network, "Download", "Mbps", "0.0");
    public static readonly Metric NetworkUpload = new(Component.Network, "Upload", "Mbps", "0.0");

    public static IReadOnlyList<Metric> All { get; } =
    [
        CpuUsage, CpuPackageTemperature, CpuClock, CpuPower,
        GpuUsage, GpuCoreTemperature, GpuMemoryJunctionTemperature, GpuVram, GpuPower,
        RamUsed, RamUsage,
        DiskSpace, DiskRead, DiskWrite, DiskTemperature,
        NetworkDownload, NetworkUpload,
    ];

    /// <summary>The Metric a Component's card graphs by default: how hard it is working.</summary>
    public static Metric Main(Component component) => component switch
    {
        Component.Cpu => CpuUsage,
        Component.Gpu => GpuUsage,
        Component.Ram => RamUsage,
        Component.Disk => DiskRead,
        Component.Network => NetworkDownload,
        _ => throw new ArgumentOutOfRangeException(nameof(component), component, null),
    };

    /// <summary>The Component's temperature, graphed on a second axis beside its main Metric, or null if it has none.</summary>
    public static Metric? Temperature(Component component) => component switch
    {
        Component.Cpu => CpuPackageTemperature,
        Component.Gpu => GpuCoreTemperature,
        Component.Disk => DiskTemperature,
        Component.Ram or Component.Network => null,
        _ => throw new ArgumentOutOfRangeException(nameof(component), component, null),
    };

    /// <summary>
    /// The Metrics Compact shows as large numbers: the main Metric and temperature where there is one, Used and
    /// Usage for RAM, and Download and Upload for Network.
    /// </summary>
    public static IReadOnlyList<Metric> Key(Component component) => component switch
    {
        Component.Ram => [RamUsed, RamUsage],
        Component.Network => [NetworkDownload, NetworkUpload],
        _ => [Main(component), Temperature(component)
            ?? throw new InvalidOperationException($"{component} has no temperature to show in Compact.")],
    };

    public static string DisplayName(Component component) => component switch
    {
        Component.Cpu => "CPU",
        Component.Gpu => "GPU",
        Component.Ram => "RAM",
        Component.Disk => "Disk",
        Component.Network => "Network",
        _ => throw new ArgumentOutOfRangeException(nameof(component), component, null),
    };
}
