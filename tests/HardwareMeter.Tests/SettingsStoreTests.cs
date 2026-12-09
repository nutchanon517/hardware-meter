using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "HardwareMeterTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private JsonSettingsStore CreateStore() => new(Path.Combine(_directory, "settings.json"));

    [Fact]
    public void Without_a_settings_file_the_spec_defaults_are_loaded()
    {
        var settings = CreateStore().Load();

        Assert.Equal("Ctrl+Shift+O", settings.OverlayHotkey);
        Assert.Equal(OverlayCorner.TopRight, settings.OverlayCorner);
        Assert.Null(settings.OverlayMonitor);
        Assert.False(settings.OverlayVisible);
        Assert.False(settings.StartWithWindows);
        Assert.Empty(settings.OpenDetails);
        Assert.Equal(Enum.GetValues<Component>(), settings.ComponentFilter);
        Assert.Null(settings.DashboardBounds);
        Assert.Equal(Component.Cpu, settings.CompactComponent);
        Assert.Equal(new Thresholds(), settings.Thresholds);
    }

    [Fact]
    public void Saved_settings_are_restored_on_the_next_launch()
    {
        var saved = new AppSettings
        {
            OverlayHotkey = "Ctrl+Alt+H",
            OverlayCorner = OverlayCorner.BottomLeft,
            OverlayMonitor = @"\\.\DISPLAY2",
            OverlayVisible = true,
            StartWithWindows = true,
            OpenDetails = new ComponentSet([Component.Network, Component.Cpu]),
            ComponentFilter = new ComponentSet([Component.Ram, Component.Gpu]),
            DashboardBounds = new PixelRect(-1500, 40, 976, 320),
            CompactComponent = Component.Network,
            Thresholds = new Thresholds
            {
                CpuTemperature = new MetricThresholds(65.5, 80),
                RamUsage = new MetricThresholds(80, 100),
            },
        };

        CreateStore().Save(saved);
        var restored = CreateStore().Load();

        Assert.Equal(saved, restored);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[1, 2, 3]")]
    [InlineData("""{ "OverlayCorner": "Middle" }""")]
    [InlineData("""{ "OverlayHotkey": null }""")]
    [InlineData("""{ "OpenDetails": null }""")]
    [InlineData("""{ "OpenDetails": ["Cpu", "Printer"] }""")]
    [InlineData("""{ "OpenDetails": [0] }""")]
    [InlineData("""{ "ComponentFilter": null }""")]
    [InlineData("""{ "ComponentFilter": [] }""")]
    [InlineData("""{ "ComponentFilter": ["Cpu", "Printer"] }""")]
    [InlineData("""{ "CompactComponent": "Printer" }""")]
    [InlineData("""{ "CompactComponent": 1 }""")]
    [InlineData("""{ "CompactComponent": null }""")]
    [InlineData("""{ "Thresholds": null }""")]
    [InlineData("""{ "Thresholds": { "CpuTemperature": null } }""")]
    [InlineData("""{ "Thresholds": { "CpuTemperature": { "Warm": 90, "Hot": 80 } } }""")]
    [InlineData("""{ "Thresholds": { "RamUsage": { "Warm": 50, "Hot": 120 } } }""")]
    public void A_corrupt_settings_file_falls_back_to_the_defaults(string contents)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"), contents);

        var settings = CreateStore().Load();

        Assert.Equal(new AppSettings(), settings);
    }

    [Fact]
    public void A_settings_file_missing_some_settings_keeps_the_defaults_for_those()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"), """{ "StartWithWindows": true }""");

        var settings = CreateStore().Load();

        Assert.True(settings.StartWithWindows);
        Assert.Equal("Ctrl+Shift+O", settings.OverlayHotkey);
        Assert.Equal(OverlayCorner.TopRight, settings.OverlayCorner);
    }

    [Fact]
    public void A_settings_file_missing_some_Thresholds_keeps_the_defaults_for_those()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "settings.json"),
            """{ "Thresholds": { "DiskTemperature": { "Warm": 45, "Hot": 55 } } }""");

        var settings = CreateStore().Load();

        Assert.Equal(new Thresholds { DiskTemperature = new MetricThresholds(45, 55) }, settings.Thresholds);
    }

    [Fact]
    public void Open_Details_are_saved_by_Component_name()
    {
        CreateStore().Save(new AppSettings { OpenDetails = new ComponentSet([Component.Gpu, Component.Cpu]) });

        var json = File.ReadAllText(Path.Combine(_directory, "settings.json"));

        Assert.Contains("\"OpenDetails\": [\n    \"Cpu\",\n    \"Gpu\"\n  ]", json.ReplaceLineEndings("\n"));
    }
}
