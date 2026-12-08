using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

/// <summary>
/// The app wired as in production, except for the seams: a fake Sensor source, a manual Clock, an in-memory
/// Settings store, a fake logon task, fake monitors, fake global hotkeys and recorded Tray notifications.
/// </summary>
internal sealed class TestApp
{
    private readonly LiveSettings _settings;

    private TestApp(FakeSensorSource sensors, ISettingsStore store, FakeHotkeyRegistrar hotkeys)
    {
        Hotkeys = hotkeys;
        Sensors = sensors;
        Clock = new ManualClock();
        ErrorLog = new RecordingErrorLog();
        var monitoring = new MonitoringCore(Sensors, Clock, ErrorLog);
        Dashboard = new DashboardViewModel(monitoring);
        Tray = new TrayViewModel(monitoring);
        _settings = new LiveSettings(store);
        Overlay = new OverlayViewModel(monitoring, _settings, ErrorLog);
        OverlayHotkey = new OverlayHotkey(_settings, Overlay, Hotkeys, Notifications, ErrorLog);
    }

    public FakeSensorSource Sensors { get; }
    public ManualClock Clock { get; }
    public RecordingErrorLog ErrorLog { get; }
    public DashboardViewModel Dashboard { get; }
    public TrayViewModel Tray { get; }
    public OverlayViewModel Overlay { get; }
    public OverlayHotkey OverlayHotkey { get; }
    public FakeHotkeyRegistrar Hotkeys { get; }
    public RecordingNotifications Notifications { get; } = new();
    public FakeStartupTask StartupTask { get; } = new();
    public FakeDisplays Displays { get; } = new();

    public static TestApp Start(
        FakeSensorSource sensors, ISettingsStore? store = null, FakeHotkeyRegistrar? hotkeys = null) =>
        new(sensors, store ?? new InMemorySettingsStore(), hotkeys ?? new FakeHotkeyRegistrar());

    /// <summary>Opens the Settings window on the same live settings the Overlay follows.</summary>
    public SettingsViewModel OpenSettings() => new(_settings, StartupTask, ErrorLog, Displays);

    public MetricViewModel CpuMetric(string name) => Metric("CPU", name);

    public MetricViewModel GpuMetric(string name) => Metric("GPU", name);

    public MetricViewModel RamMetric(string name) => Metric("RAM", name);

    public MetricViewModel DiskMetric(string name) => Metric("Disk", name);

    public MetricViewModel NetworkMetric(string name) => Metric("Network", name);

    public ComponentCardViewModel Card(string title) => Dashboard.Cards.Single(c => c.Title == title);

    private MetricViewModel Metric(string card, string name) =>
        Card(card).Metrics.Single(m => m.Name == name);
}
