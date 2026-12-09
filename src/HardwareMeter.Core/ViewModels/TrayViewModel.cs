using System.Globalization;
using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.Core.ViewModels;

/// <summary>
/// The Tray icon: the CPU package temperature drawn into the icon, coloured by its Band against the CPU temperature
/// Thresholds, and a tooltip summarising the key Metrics.
/// </summary>
public sealed class TrayViewModel : ObservableObject
{
    private string _temperatureText = Metric.Unavailable;
    private Band _band = Band.Unavailable;
    private string _tooltip;

    public TrayViewModel(MonitoringCore monitoring, LiveSettings settings)
    {
        _tooltip = Summary(monitoring);
        monitoring.Updated += (_, _) => Show(monitoring, settings);
        settings.Changed += (_, _) => Band = BandOf(monitoring, settings);
    }

    /// <summary>The whole-number CPU package temperature, for example "57", or "—" when it can't be read.</summary>
    public string TemperatureText
    {
        get => _temperatureText;
        private set => SetField(ref _temperatureText, value);
    }

    /// <summary>The CPU package temperature's Band, which sets the icon's colour: green, yellow, red or neutral.</summary>
    public Band Band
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

    private void Show(MonitoringCore monitoring, LiveSettings settings)
    {
        var celsius = monitoring.Current(MetricCatalogue.CpuPackageTemperature)?.Value;
        TemperatureText = celsius is { } c ? c.ToString("0", CultureInfo.InvariantCulture) : Metric.Unavailable;
        Band = BandOf(monitoring, settings);
        Tooltip = Summary(monitoring);
    }

    private static Band BandOf(MonitoringCore monitoring, LiveSettings settings) =>
        // Through the same path as the Dashboard and the Overlay, so all three show the same Band for the same Reading.
        settings.Current.Thresholds.BandOf(
            MetricCatalogue.CpuPackageTemperature, monitoring.Current(MetricCatalogue.CpuPackageTemperature))
        ?? Band.Unavailable;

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
