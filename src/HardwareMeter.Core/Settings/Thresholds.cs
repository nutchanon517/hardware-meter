using System.Globalization;
using HardwareMeter.Core.Monitoring;

namespace HardwareMeter.Core.Settings;

/// <summary>One Metric's two Thresholds: a Reading at or above Warm is Warm, and at or above Hot is Hot.</summary>
public sealed record MetricThresholds(double Warm, double Hot)
{
    /// <summary>
    /// The Band of a Reading's value, compared unrounded, so 69.9 is Normal against a Warm Threshold of 70 even
    /// though it shows as "70". A Reading with no value is Unavailable.
    /// </summary>
    public Band BandOf(double? value) => value switch
    {
        null => Band.Unavailable,
        { } v when v >= Hot => Band.Hot,
        { } v when v >= Warm => Band.Warm,
        _ => Band.Normal,
    };
}

/// <summary>
/// The user's Thresholds for the seven Metrics that have them, the temperatures and usage percentages, with the
/// spec's defaults. No other Metric has a Band.
/// </summary>
public sealed record Thresholds
{
    /// <summary>The CPU package temperature's Thresholds.</summary>
    public MetricThresholds CpuTemperature { get; init; } = new(70, 85);

    /// <summary>The GPU core temperature's Thresholds.</summary>
    public MetricThresholds GpuTemperature { get; init; } = new(70, 85);

    /// <summary>The GPU memory junction temperature's Thresholds.</summary>
    public MetricThresholds GpuMemoryTemperature { get; init; } = new(90, 100);

    /// <summary>The Disk temperature's Thresholds.</summary>
    public MetricThresholds DiskTemperature { get; init; } = new(50, 60);

    /// <summary>The CPU usage's Thresholds.</summary>
    public MetricThresholds CpuUsage { get; init; } = new(70, 90);

    /// <summary>The GPU usage's Thresholds.</summary>
    public MetricThresholds GpuUsage { get; init; } = new(70, 90);

    /// <summary>The RAM usage's Thresholds.</summary>
    public MetricThresholds RamUsage { get; init; } = new(75, 90);

    /// <summary>The Metrics that have Thresholds, temperatures first, in the order Settings lists them.</summary>
    public static IReadOnlyList<Metric> Metrics { get; } =
    [
        MetricCatalogue.CpuPackageTemperature, MetricCatalogue.GpuCoreTemperature,
        MetricCatalogue.GpuMemoryJunctionTemperature, MetricCatalogue.DiskTemperature,
        MetricCatalogue.CpuUsage, MetricCatalogue.GpuUsage, MetricCatalogue.RamUsage,
    ];

    /// <summary>A Metric's Thresholds, or null for a Metric that has none.</summary>
    public MetricThresholds? For(Metric metric) =>
        metric == MetricCatalogue.CpuPackageTemperature ? CpuTemperature
        : metric == MetricCatalogue.GpuCoreTemperature ? GpuTemperature
        : metric == MetricCatalogue.GpuMemoryJunctionTemperature ? GpuMemoryTemperature
        : metric == MetricCatalogue.DiskTemperature ? DiskTemperature
        : metric == MetricCatalogue.CpuUsage ? CpuUsage
        : metric == MetricCatalogue.GpuUsage ? GpuUsage
        : metric == MetricCatalogue.RamUsage ? RamUsage
        : null;

    /// <summary>These Thresholds with one Metric's replaced.</summary>
    public Thresholds With(Metric metric, MetricThresholds thresholds)
    {
        if (metric == MetricCatalogue.CpuPackageTemperature) return this with { CpuTemperature = thresholds };
        if (metric == MetricCatalogue.GpuCoreTemperature) return this with { GpuTemperature = thresholds };
        if (metric == MetricCatalogue.GpuMemoryJunctionTemperature) return this with { GpuMemoryTemperature = thresholds };
        if (metric == MetricCatalogue.DiskTemperature) return this with { DiskTemperature = thresholds };
        if (metric == MetricCatalogue.CpuUsage) return this with { CpuUsage = thresholds };
        if (metric == MetricCatalogue.GpuUsage) return this with { GpuUsage = thresholds };
        if (metric == MetricCatalogue.RamUsage) return this with { RamUsage = thresholds };
        throw new ArgumentException($"{metric.Component} {metric.DisplayName} has no Thresholds.", nameof(metric));
    }

    /// <summary>The Band of a Metric's Reading, or null for a Metric that has no Thresholds.</summary>
    public Band? BandOf(Metric metric, Reading? reading) => For(metric)?.BandOf(reading?.Value);

    /// <summary>
    /// Why these Thresholds can't be a Metric's, or null when they can: Warm must be below Hot, temperatures within
    /// 0–150 °C and percentages within 0–100.
    /// </summary>
    public static string? Problem(Metric metric, MetricThresholds thresholds)
    {
        var max = Maximum(metric);
        if (!(thresholds.Warm >= 0 && thresholds.Hot <= max && thresholds.Warm <= max && thresholds.Hot >= 0))
            return $"Thresholds must be between 0 and {max.ToString(CultureInfo.InvariantCulture)} {metric.Unit}.";
        if (thresholds.Warm >= thresholds.Hot)
            return "Warm must be below Hot.";
        return null;
    }

    /// <summary>Whether every Metric's Thresholds are there and valid, as a settings file may not have them.</summary>
    public bool AreValid() => Metrics.All(m => For(m) is { } t && Problem(m, t) is null);

    private static double Maximum(Metric metric) => metric.Unit switch
    {
        "°C" => 150,
        "%" => 100,
        _ => throw new ArgumentException($"{metric.Component} {metric.DisplayName} has no Thresholds.", nameof(metric)),
    };
}
