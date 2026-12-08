using System.Globalization;
using HardwareMeter.Core.Monitoring;

namespace HardwareMeter.Core.ViewModels;

/// <summary>How hot the CPU is, which sets the Tray icon's colour.</summary>
public enum TemperatureBand
{
    /// <summary>The temperature can't be read: a neutral icon.</summary>
    Unavailable,

    /// <summary>Below 70 °C: green.</summary>
    Normal,

    /// <summary>70 °C to 85 °C inclusive: yellow.</summary>
    Warm,

    /// <summary>Above 85 °C: red.</summary>
    Hot,
}

/// <summary>
/// The Tray icon: the CPU package temperature drawn into the icon, coloured by band, and a tooltip
/// summarising the key Metrics.
/// </summary>
public sealed class TrayViewModel : ObservableObject
{
    public const double WarmFrom = 70;
    public const double HotAbove = 85;

    private string _temperatureText = Metric.Unavailable;
    private TemperatureBand _band = TemperatureBand.Unavailable;
    private string _tooltip;

    public TrayViewModel(MonitoringCore monitoring)
    {
        _tooltip = Summary(monitoring);
        monitoring.Updated += (_, _) => Show(monitoring);
    }

    /// <summary>The whole-number CPU package temperature, for example "57", or "—" when it can't be read.</summary>
    public string TemperatureText
    {
        get => _temperatureText;
        private set => SetField(ref _temperatureText, value);
    }

    public TemperatureBand Band
    {
        get => _band;
        private set => SetField(ref _band, value);
    }

    /// <summary>
    /// CPU, GPU and RAM at a glance, one line each. Kept under the 128 characters the notification area allows.
    /// </summary>
    public string Tooltip
    {
        get => _tooltip;
        private set => SetField(ref _tooltip, value);
    }

    /// <summary>
    /// The band a temperature in °C falls in. It is compared unrounded, as the issue's boundaries (69.9, 85.1)
    /// require, so 69.9 is Normal even though the icon shows "70".
    /// </summary>
    public static TemperatureBand BandOf(double? celsius) => celsius switch
    {
        null => TemperatureBand.Unavailable,
        < WarmFrom => TemperatureBand.Normal,
        <= HotAbove => TemperatureBand.Warm,
        _ => TemperatureBand.Hot,
    };

    private void Show(MonitoringCore monitoring)
    {
        var celsius = monitoring.Current(MetricCatalogue.CpuPackageTemperature)?.Value;
        TemperatureText = celsius is { } c ? c.ToString("0", CultureInfo.InvariantCulture) : Metric.Unavailable;
        Band = BandOf(celsius);
        Tooltip = Summary(monitoring);
    }

    private static string Summary(MonitoringCore monitoring)
    {
        string Value(Metric metric) => metric.Format(monitoring.Current(metric));

        return string.Join('\n',
            "Hardware Meter",
            $"CPU {Value(MetricCatalogue.CpuUsage)} · {Value(MetricCatalogue.CpuPackageTemperature)}",
            $"GPU {Value(MetricCatalogue.GpuUsage)} · {Value(MetricCatalogue.GpuCoreTemperature)}",
            $"RAM {Value(MetricCatalogue.RamUsage)}");
    }
}
