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
    public void An_edited_Threshold_is_only_a_draft_until_Apply()
    {
        var settings = Open();
        var row = Row(settings, "GPU temperature");

        row.Hot = "92.5";

        Assert.Equal("92.5", row.Hot);
        Assert.True(settings.HasUnappliedThresholds);
        Assert.Null(_store.Saved);
    }

    [Fact]
    public void Apply_saves_every_edited_Threshold_and_they_survive_a_restart()
    {
        var settings = Open();
        Row(settings, "GPU temperature").Hot = "92.5";
        Row(settings, "GPU temperature").Warm = "80";
        Row(settings, "RAM usage").Warm = "60";

        settings.ApplyThresholds();

        Assert.Null(settings.Error);
        Assert.False(settings.HasUnappliedThresholds);
        Assert.Equal(new MetricThresholds(80, 92.5), _store.Saved!.Thresholds.GpuTemperature);
        Assert.Equal(new MetricThresholds(60, 90), _store.Saved!.Thresholds.RamUsage);
        Assert.Equal("92.5", Row(Open(), "GPU temperature").Hot);
        Assert.Equal("80", Row(Open(), "GPU temperature").Warm);
    }

    [Fact]
    public void Warm_and_Hot_can_both_be_raised_past_the_old_Hot_in_one_Apply()
    {
        var settings = Open();
        var row = Row(settings, "CPU temperature");

        row.Warm = "90";
        row.Hot = "95";
        settings.ApplyThresholds();

        Assert.Null(settings.Error);
        Assert.Equal(new MetricThresholds(90, 95), _store.Saved!.Thresholds.CpuTemperature);
    }

    [Fact]
    public void Apply_takes_effect_at_once_while_Settings_stays_open()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();
        var settings = app.OpenSettings();

        // Fixture: CPU package 57 °C.
        settings.Thresholds.Single(t => t.Label == "CPU temperature").Warm = "50";
        Assert.Equal(Band.Normal, app.CpuMetric("Temperature").Band);
        settings.ApplyThresholds();

        Assert.Equal(Band.Warm, app.CpuMetric("Temperature").Band);
    }

    [Theory]
    [InlineData("85", "Warm must be below Hot.")]
    [InlineData("151", "Thresholds must be between 0 and 150 °C.")]
    [InlineData("", "Enter a number.")]
    [InlineData(".", "Enter a number.")]
    public void An_invalid_Threshold_is_rejected_with_a_message_and_nothing_is_saved(string input, string message)
    {
        var settings = Open();
        var row = Row(settings, "CPU temperature");
        Row(settings, "RAM usage").Warm = "60";

        row.Warm = input;
        settings.ApplyThresholds();

        Assert.Equal($"CPU temperature: {message}", settings.Error);
        Assert.Null(_store.Saved);
        // The draft stays as typed, so it can be corrected.
        Assert.Equal(input, row.Warm);
        Assert.True(settings.HasUnappliedThresholds);
    }

    [Fact]
    public void A_Hot_Threshold_at_or_below_Warm_is_rejected()
    {
        var settings = Open();

        Row(settings, "RAM usage").Hot = "75";
        settings.ApplyThresholds();

        Assert.Equal("RAM usage: Warm must be below Hot.", settings.Error);
    }

    [Fact]
    public void A_usage_Threshold_above_100_is_rejected()
    {
        var settings = Open();

        Row(settings, "CPU usage").Hot = "101";
        settings.ApplyThresholds();

        Assert.Equal("CPU usage: Thresholds must be between 0 and 100 %.", settings.Error);
    }

    [Fact]
    public void Hot_can_be_set_to_the_maximum()
    {
        var settings = Open();

        Row(settings, "CPU usage").Hot = "100";
        settings.ApplyThresholds();

        Assert.Null(settings.Error);
        Assert.Equal(new MetricThresholds(70, 100), _store.Saved!.Thresholds.CpuUsage);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("7", true)]
    [InlineData("150", true)]
    [InlineData("92.", true)]
    [InlineData("92.5", true)]
    [InlineData("92.55", true)]
    [InlineData("92.555", false)]
    [InlineData("1500", false)]
    [InlineData("-5", false)]
    [InlineData("1e3", false)]
    [InlineData("abc", false)]
    [InlineData("9 0", false)]
    [InlineData("9.2.5", false)]
    [InlineData("92,5", false)]
    public void A_Threshold_field_accepts_only_a_number(string text, bool accepted)
    {
        Assert.Equal(accepted, ThresholdViewModel.Accepts(text));
    }

    [Fact]
    public void Reset_to_defaults_restores_the_spec_table_and_drops_drafts()
    {
        var settings = Open();
        Row(settings, "Disk temperature").Hot = "70";
        settings.ApplyThresholds();
        Row(settings, "RAM usage").Warm = "50";
        var changed = new List<string?>();
        Row(settings, "Disk temperature").PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.ResetThresholds();

        Assert.Equal(new Thresholds(), _store.Saved!.Thresholds);
        Assert.Equal("60", Row(settings, "Disk temperature").Hot);
        Assert.Equal("75", Row(settings, "RAM usage").Warm);
        Assert.False(settings.HasUnappliedThresholds);
        Assert.Contains(nameof(ThresholdViewModel.Hot), changed);
    }

    [Fact]
    public void Thresholds_that_cannot_be_saved_stay_unapplied_and_say_why()
    {
        var settings = Open();
        _store.FailSave = true;
        var row = Row(settings, "CPU temperature");

        row.Warm = "60";
        settings.ApplyThresholds();

        Assert.Equal("Couldn't save the Thresholds. See the log for details.", settings.Error);
        Assert.True(settings.HasUnappliedThresholds);
        Assert.Null(_store.Saved);
    }

    [Fact]
    public void A_later_successful_Apply_clears_the_error()
    {
        var settings = Open();
        Row(settings, "CPU temperature").Warm = "";
        settings.ApplyThresholds();

        Row(settings, "CPU temperature").Warm = "60";
        settings.ApplyThresholds();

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
