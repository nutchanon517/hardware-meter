namespace HardwareMeter.Tests;

public class DashboardGpuCardTests
{
    [Fact]
    public void The_GPU_card_follows_the_CPU_card()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["CPU", "GPU"], app.Dashboard.Cards.Select(c => c.Title));
        Assert.Equal(
            ["Usage", "Temperature", "Memory temperature", "VRAM", "Power"],
            app.Dashboard.Cards[1].Metrics.Select(m => m.Name));
    }

    [Fact]
    public void After_a_tick_the_GPU_card_shows_the_RTX_5070s_usage_temperatures_and_power()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture, GpuNvidia: Load "GPU Core" = 7, Temperature "GPU Core" = 43.7,
        // Temperature "GPU Memory Junction" = 54, Power "GPU Package" = 37.18.
        Assert.Equal("7 %", app.GpuMetric("Usage").ValueText);
        Assert.Equal("44 °C", app.GpuMetric("Temperature").ValueText);
        Assert.Equal("54 °C", app.GpuMetric("Memory temperature").ValueText);
        Assert.Equal("37 W", app.GpuMetric("Power").ValueText);
    }

    [Fact]
    public void VRAM_shows_used_and_total_in_GB()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        app.Clock.Tick();

        // Fixture, GpuNvidia SmallData: "GPU Memory Used" = 7856 MiB, "GPU Memory Total" = 12227 MiB
        // (a 12 GiB card). Binary GB, as Task Manager shows: 7856 / 1024 = 7.67, 12227 / 1024 = 11.94.
        Assert.Equal("7.7 / 11.9 GB", app.GpuMetric("VRAM").ValueText);
    }

    [Fact]
    public void Without_a_VRAM_total_Sensor_VRAM_shows_a_dash()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.Remove("GpuNvidia", "SmallData", "GPU Memory Total");

        app.Clock.Tick();

        Assert.Equal("—", app.GpuMetric("VRAM").ValueText);
        Assert.Equal("No sensor found", app.GpuMetric("VRAM").UnavailableReason);
    }

    [Fact]
    public void The_integrated_GPUs_Sensors_never_produce_a_Metric()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        // Without the RTX 5070, give the integrated GPU every Sensor the discrete one had, names included.
        foreach (var sensor in app.Sensors.RemoveHardware("GpuNvidia"))
            app.Sensors.Add(sensor with { HardwareType = "GpuIntel", HardwareName = "Intel(R) UHD Graphics 770" });

        app.Clock.Tick();

        Assert.All(app.Dashboard.Cards.Single(c => c.Title == "GPU").Metrics, m =>
        {
            Assert.Equal("—", m.ValueText);
            Assert.Equal("No sensor found", m.UnavailableReason);
        });
    }

    [Fact]
    public void GPU_Metrics_do_not_need_PawnIO()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithoutPawnIo());

        app.Clock.Tick();

        // Fixture without PawnIO, GpuNvidia: Load "GPU Core" = 29, Power "GPU Package" = 76.69.
        Assert.Equal("29 %", app.GpuMetric("Usage").ValueText);
        Assert.Equal("77 W", app.GpuMetric("Power").ValueText);
    }
}
