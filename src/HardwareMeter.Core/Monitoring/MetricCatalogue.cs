using System.Globalization;

namespace HardwareMeter.Core.Monitoring;

/// <summary>A physical part of the PC that the app monitors.</summary>
public enum Component
{
    Cpu,
}

/// <summary>One named, stable quantity the user sees for a Component.</summary>
public sealed record Metric(Component Component, string DisplayName, string Unit, string NumberFormat)
{
    /// <summary>Formats a value for display, for example "0.8 %" or "57 °C".</summary>
    public string Format(double value) =>
        $"{value.ToString(NumberFormat, CultureInfo.InvariantCulture)} {Unit}";
}

/// <summary>The fixed, ordered list of Metrics: the single source of truth for what the user sees.</summary>
public static class MetricCatalogue
{
    public static readonly Metric CpuUsage = new(Component.Cpu, "Usage", "%", "0.0");
    public static readonly Metric CpuPackageTemperature = new(Component.Cpu, "Temperature", "°C", "0");

    public static IReadOnlyList<Metric> All { get; } = [CpuUsage, CpuPackageTemperature];

    public static string DisplayName(Component component) => component switch
    {
        Component.Cpu => "CPU",
        _ => throw new ArgumentOutOfRangeException(nameof(component), component, null),
    };
}
