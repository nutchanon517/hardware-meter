using System.Globalization;

namespace HardwareMeter.Core.Monitoring;

/// <summary>A physical part of the PC that the app monitors.</summary>
public enum Component
{
    Cpu,
    Gpu,
}

/// <summary>One named, stable quantity the user sees for a Component.</summary>
public sealed record Metric(Component Component, string DisplayName, string Unit, string NumberFormat)
{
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

    public static IReadOnlyList<Metric> All { get; } =
    [
        CpuUsage, CpuPackageTemperature, CpuClock, CpuPower,
        GpuUsage, GpuCoreTemperature, GpuMemoryJunctionTemperature, GpuVram, GpuPower,
    ];

    public static string DisplayName(Component component) => component switch
    {
        Component.Cpu => "CPU",
        Component.Gpu => "GPU",
        _ => throw new ArgumentOutOfRangeException(nameof(component), component, null),
    };
}
