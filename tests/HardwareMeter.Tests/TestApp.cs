using HardwareMeter.Core;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

/// <summary>
/// The app's <see cref="AppCore"/>, wired as in production, on fakes for the seams: a fake Sensor source, a manual
/// Clock, an in-memory Settings store, a fake logon task, fake monitors, fake global hotkeys and recorded Tray
/// notifications.
/// </summary>
internal sealed class TestApp
{
    private readonly AppCore _core;

    private TestApp(FakeSensorSource sensors, ISettingsStore store, FakeHotkeyRegistrar hotkeys)
    {
        Sensors = sensors;
        Hotkeys = hotkeys;
        _core = new AppCore(Sensors, Clock, store, ErrorLog, StartupTask, Displays);
        // As in the App, the hotkey starts once the Tray icon can show its notifications.
        OverlayHotkey = _core.StartOverlayHotkey(Hotkeys, Notifications);
    }

    public FakeSensorSource Sensors { get; }
    public ManualClock Clock { get; } = new();
    public RecordingErrorLog ErrorLog { get; } = new();
    public DashboardViewModel Dashboard => _core.Dashboard;
    public TrayViewModel Tray => _core.Tray;
    public OverlayViewModel Overlay => _core.Overlay;
    public OverlayHotkey OverlayHotkey { get; }
    public FakeHotkeyRegistrar Hotkeys { get; }
    public RecordingNotifications Notifications { get; } = new();
    public FakeStartupTask StartupTask { get; } = new();
    public FakeDisplays Displays { get; } = new();

    public static TestApp Start(
        FakeSensorSource sensors, ISettingsStore? store = null, FakeHotkeyRegistrar? hotkeys = null) =>
        new(sensors, store ?? new InMemorySettingsStore(), hotkeys ?? new FakeHotkeyRegistrar());

    /// <summary>Opens the Settings window on the same live settings the Overlay follows.</summary>
    public SettingsViewModel OpenSettings() => _core.OpenSettings();

    public MetricViewModel CpuMetric(string name) => Metric("CPU", name);

    public MetricViewModel GpuMetric(string name) => Metric("GPU", name);

    public MetricViewModel RamMetric(string name) => Metric("RAM", name);

    public MetricViewModel DiskMetric(string name) => Metric("Disk", name);

    public MetricViewModel NetworkMetric(string name) => Metric("Network", name);

    public ComponentCardViewModel Card(string title) => Dashboard.Cards.Single(c => c.Title == title);

    /// <summary>A Component's toggle in the Component filter's toolbar.</summary>
    public ComponentToggleViewModel Toggle(string title) => Dashboard.Filter.Single(t => t.Title == title);

    private MetricViewModel Metric(string card, string name) =>
        Card(card).Metrics.Single(m => m.Name == name);
}
