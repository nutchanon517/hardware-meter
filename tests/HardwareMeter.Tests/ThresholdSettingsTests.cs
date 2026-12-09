using HardwareMeter.Core.Monitoring;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.Tests;

public class ThresholdSettingsTests
{
    private readonly InMemorySettingsStore _store = new();

    // A new LiveSettings each time, as the app has after a restart.
    private SettingsViewModel Open() => new(new LiveSettings(_store), new FakeStartupTask(), new RecordingErrorLog(), new FakeDisplays());

    private static ThresholdViewModel Row(SettingsViewModel settings, string label) =>
        settings.Thresholds.Single(t => t.Label == label);

    [Fact]
    public void Settings_lists_Warm_and_Hot_for_each_of_the_seven_Metrics_with_their_defaults()
    {
        var rows = Open().Thresholds;

        Assert.Equal(
            ["CPU temperature", "GPU temperature", "GPU memory temperature", "Disk temperature",
             "CPU usage", "GPU usage", "RAM usage"],
            rows.Select(r => r.Label));
        Assert.Equal(("70", "85", "°C"), (rows[0].Warm, rows[0].Hot, rows[0].Unit));
        Assert.Equal(("75", "90", "%"), (rows[6].Warm, rows[6].Hot, rows[6].Unit));
    }

    [Fact]
    public void A_changed_Threshold_is_saved_and_survives_a_restart()
    {
        var settings = Open();

        Row(settings, "GPU temperature").Hot = "92.5";
        Row(settings, "GPU temperature").Warm = "80";

        Assert.Null(settings.Error);
        Assert.Equal(new MetricThresholds(80, 92.5), _store.Saved!.Thresholds.GpuTemperature);
        Assert.Equal("92.5", Row(Open(), "GPU temperature").Hot);
        Assert.Equal("80", Row(Open(), "GPU temperature").Warm);
    }

    [Theory]
    [InlineData("85", "Warm must be below Hot.")]
    [InlineData("151", "Thresholds must be between 0 and 150 °C.")]
    [InlineData("-5", "Thresholds must be between 0 and 150 °C.")]
    [InlineData("hot", "Enter a number.")]
    [InlineData("", "Enter a number.")]
    public void An_invalid_Warm_Threshold_is_rejected_with_a_message_and_the_old_value_kept(string input, string message)
    {
        var settings = Open();
        var row = Row(settings, "CPU temperature");
        var changed = new List<string?>();
        row.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        row.Warm = input;

        Assert.Equal($"CPU temperature: {message}", settings.Error);
        Assert.Equal("70", row.Warm);
        Assert.Contains(nameof(ThresholdViewModel.Warm), changed);
        Assert.Null(_store.Saved);
    }

    [Fact]
    public void A_Hot_Threshold_at_or_below_Warm_is_rejected()
    {
        var settings = Open();
        var row = Row(settings, "RAM usage");

        row.Hot = "75";

        Assert.Equal("RAM usage: Warm must be below Hot.", settings.Error);
        Assert.Equal("90", row.Hot);
    }

    [Fact]
    public void A_usage_Threshold_above_100_is_rejected()
    {
        var settings = Open();

        Row(settings, "CPU usage").Hot = "101";

        Assert.Equal("CPU usage: Thresholds must be between 0 and 100 %.", settings.Error);
    }

    [Fact]
    public void Hot_can_be_set_to_the_maximum()
    {
        var settings = Open();

        Row(settings, "CPU usage").Hot = "100";

        Assert.Null(settings.Error);
        Assert.Equal(new MetricThresholds(70, 100), _store.Saved!.Thresholds.CpuUsage);
    }

    [Fact]
    public void Reset_to_defaults_restores_the_spec_table()
    {
        var settings = Open();
        Row(settings, "Disk temperature").Hot = "70";
        Row(settings, "RAM usage").Warm = "50";
        var changed = new List<string?>();
        Row(settings, "Disk temperature").PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.ResetThresholds();

        Assert.Equal(new Thresholds(), _store.Saved!.Thresholds);
        Assert.Equal("60", Row(settings, "Disk temperature").Hot);
        Assert.Equal("75", Row(settings, "RAM usage").Warm);
        Assert.Contains(nameof(ThresholdViewModel.Hot), changed);
    }

    [Fact]
    public void A_Threshold_that_cannot_be_saved_keeps_its_old_value_and_says_why()
    {
        var settings = Open();
        _store.FailSave = true;
        var row = Row(settings, "CPU temperature");

        row.Warm = "60";

        Assert.Equal("70", row.Warm);
        Assert.Equal("Couldn't save the CPU temperature Thresholds. See the log for details.", settings.Error);
    }

    [Fact]
    public void A_later_valid_Threshold_clears_the_error()
    {
        var settings = Open();
        Row(settings, "CPU temperature").Warm = "abc";

        Row(settings, "CPU temperature").Warm = "60";

        Assert.Null(settings.Error);
    }

    [Fact]
    public void The_Tray_icon_follows_the_CPU_temperature_Thresholds()
    {
        var store = new InMemorySettingsStore(new AppSettings
        {
            Thresholds = new Thresholds { CpuTemperature = new MetricThresholds(50, 55) },
        });
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo(), store);

        app.Clock.Tick();

        // Fixture: CPU package 57 °C.
        Assert.Equal(Band.Hot, app.Tray.Band);
    }
}
