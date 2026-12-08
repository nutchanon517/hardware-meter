namespace HardwareMeter.Tests;

public class DashboardTests
{
    [Fact]
    public void The_Dashboard_shows_the_CPU_GPU_RAM_Disk_and_Network_cards_in_that_order()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["CPU", "GPU", "RAM", "Disk", "Network"], app.Dashboard.Cards.Select(c => c.Title));
    }

    [Fact]
    public void RAM_Disk_and_Network_show_the_latest_Readings_every_tick()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Clock.Tick();

        app.Sensors.SetOn("Total Memory", "Load", "Memory", 42f);
        app.Sensors.Set("Storage", "Temperature", "Composite Temperature", 60f);
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Download Speed", 1_250_000f);
        app.Clock.Tick();

        Assert.Equal("42 %", app.RamMetric("Usage").ValueText);
        Assert.Equal("60 °C", app.DiskMetric("Temperature").ValueText);
        Assert.Equal("10.0 Mbps", app.NetworkMetric("Download").ValueText);
    }
}
