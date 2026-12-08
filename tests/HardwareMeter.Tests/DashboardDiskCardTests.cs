namespace HardwareMeter.Tests;

public class DashboardDiskCardTests
{
    [Fact]
    public void The_Disk_card_shows_space_read_and_write_speed_and_temperature()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["Space", "Read", "Write", "Temperature"], app.Card("Disk").Metrics.Select(m => m.Name));
    }

    [Fact]
    public void Disk_space_shows_used_and_total_in_GB()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture, Storage "WDS100T1X0E": Data "Total Space" = 1000.20 GB, "Free Space" = 145.88 GB (decimal).
        // Shown in binary GB like RAM and VRAM, as Windows does: 854.32 GB used = 795.6, 1000.20 GB = 931.5.
        Assert.Equal("796 / 932 GB", app.DiskMetric("Space").ValueText);
    }

    [Fact]
    public void Disk_read_and_write_speed_are_in_MB_per_second()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture: Throughput "Read Rate" = 54229360 B/s, "Write Rate" = 415993 B/s; binary MB as Task Manager.
        Assert.Equal("51.7 MB/s", app.DiskMetric("Read").ValueText);
        Assert.Equal("0.4 MB/s", app.DiskMetric("Write").ValueText);
    }

    [Fact]
    public void Disk_temperature_is_the_composite_temperature()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture: Temperature "Composite Temperature" = 51; "Warning Temperature" = 83 is a threshold.
        Assert.Equal("51 °C", app.DiskMetric("Temperature").ValueText);
    }

    [Fact]
    public void Disk_Metrics_come_from_the_system_drive_not_another_disk()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        // A second disk, listed first, that doesn't hold Windows.
        var systemDisk = app.Sensors.RemoveHardware("Storage");
        foreach (var sensor in systemDisk)
        {
            app.Sensors.Add(sensor with
            {
                HardwareName = "Data disk",
                HardwareIdentifier = "/hdd/1",
                Value = sensor.Name == "Composite Temperature" ? 30f : sensor.Value,
            });
        }
        foreach (var sensor in systemDisk)
            app.Sensors.Add(sensor);

        app.Clock.Tick();

        Assert.Equal("51 °C", app.DiskMetric("Temperature").ValueText);
    }

    [Fact]
    public void When_no_disk_holds_the_system_drive_Disk_Metrics_show_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.SystemDisk = null;

        app.Clock.Tick();

        Assert.All(app.Card("Disk").Metrics, m =>
        {
            Assert.Equal("—", m.ValueText);
            Assert.Equal("No sensor found", m.UnavailableReason);
        });
    }

    [Fact]
    public void Disk_Metrics_do_not_need_PawnIO()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        Assert.All(app.Card("Disk").Metrics, m => Assert.NotEqual("—", m.ValueText));
    }
}
