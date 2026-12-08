namespace HardwareMeter.Tests;

public class DashboardRamCardTests
{
    [Fact]
    public void The_RAM_card_shows_used_and_usage()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["Used", "Usage"], app.Card("RAM").Metrics.Select(m => m.Name));
    }

    [Fact]
    public void RAM_shows_used_and_total_in_GB_and_usage()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture, Memory "Total Memory": Data "Memory Used" = 27.70 GiB, "Memory Available" = 4.03 GiB,
        // so the total is 31.73 GiB (32 GiB installed); Load "Memory" = 87.30 %.
        Assert.Equal("27.7 / 31.7 GB", app.RamMetric("Used").ValueText);
        Assert.Equal("87 %", app.RamMetric("Usage").ValueText);
    }

    [Fact]
    public void RAM_is_the_physical_memory_not_Windows_virtual_memory()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        // "Virtual Memory" has Sensors with the same names; only "Total Memory" is physical RAM.
        app.Sensors.SetOn("Total Memory", "Data", "Memory Used", 8f);
        app.Sensors.SetOn("Total Memory", "Data", "Memory Available", 24f);
        app.Sensors.SetOn("Total Memory", "Load", "Memory", 25f);

        app.Clock.Tick();

        Assert.Equal("8.0 / 32.0 GB", app.RamMetric("Used").ValueText);
        Assert.Equal("25 %", app.RamMetric("Usage").ValueText);
    }

    [Fact]
    public void Without_a_Memory_Available_Sensor_RAM_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Remove("Memory", "Data", "Memory Available");

        app.Clock.Tick();

        Assert.Equal("—", app.RamMetric("Used").ValueText);
        Assert.Equal("No sensor found", app.RamMetric("Used").UnavailableReason);
    }

    [Fact]
    public void RAM_Metrics_do_not_need_PawnIO()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        Assert.NotEqual("—", app.RamMetric("Used").ValueText);
        Assert.NotEqual("—", app.RamMetric("Usage").ValueText);
    }
}
