namespace HardwareMeter.Tests;

public class DashboardNetworkCardTests
{
    // 1,250,000 B/s is 10 Mbps.
    private const float TenMbps = 1_250_000f;

    [Fact]
    public void The_Network_card_shows_download_and_upload()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());

        Assert.Equal(["Download", "Upload"], app.Card("Network").Metrics.Select(m => m.Name));
    }

    [Fact]
    public void Network_speed_is_in_Mbps()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Download Speed", 2.5f * TenMbps);
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Upload Speed", 0.1f * TenMbps);

        app.Clock.Tick();

        Assert.Equal("25.0 Mbps", app.NetworkMetric("Download").ValueText);
        Assert.Equal("1.0 Mbps", app.NetworkMetric("Upload").ValueText);
    }

    [Fact]
    public void Network_speed_is_the_sum_of_two_active_adapters()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        // Ethernet and Wi-Fi both connected.
        app.Sensors.ActiveNetworkAdapters.Add(app.Sensors.HardwareIdentifierOf("Wi-Fi"));
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Download Speed", 2 * TenMbps);
        app.Sensors.SetOn("Wi-Fi", "Throughput", "Download Speed", TenMbps);
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Upload Speed", TenMbps / 2);
        app.Sensors.SetOn("Wi-Fi", "Throughput", "Upload Speed", TenMbps / 4);

        app.Clock.Tick();

        Assert.Equal("30.0 Mbps", app.NetworkMetric("Download").ValueText);
        Assert.Equal("7.5 Mbps", app.NetworkMetric("Upload").ValueText);
    }

    [Fact]
    public void Inactive_adapters_and_filter_layers_are_not_counted()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Download Speed", TenMbps);
        // Each filter layer repeats its adapter's traffic, Tailscale tunnels over Ethernet 5, and Wi-Fi is down.
        app.Sensors.SetOn("Ethernet 5-QoS Packet Scheduler-0000", "Throughput", "Download Speed", TenMbps);
        app.Sensors.SetOn("Ethernet 5-WFP 802.3 MAC Layer LightWeight Filter-0000", "Throughput", "Download Speed", TenMbps);
        app.Sensors.SetOn("Tailscale", "Throughput", "Download Speed", TenMbps);
        app.Sensors.SetOn("Wi-Fi", "Throughput", "Download Speed", 5 * TenMbps);

        app.Clock.Tick();

        Assert.Equal("10.0 Mbps", app.NetworkMetric("Download").ValueText);
    }

    [Fact]
    public void An_adapter_that_becomes_active_is_counted_on_the_next_tick()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.SetOn("Ethernet 5", "Throughput", "Download Speed", TenMbps);
        app.Sensors.SetOn("Wi-Fi", "Throughput", "Download Speed", TenMbps);
        app.Clock.Tick();

        app.Sensors.ActiveNetworkAdapters.Add(app.Sensors.HardwareIdentifierOf("Wi-Fi"));
        app.Clock.Tick();

        Assert.Equal("20.0 Mbps", app.NetworkMetric("Download").ValueText);
    }

    [Fact]
    public void With_no_active_adapter_Network_shows_0_Mbps()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        // Offline: no traffic, rather than a missing Sensor.
        app.Sensors.ActiveNetworkAdapters.Clear();

        app.Clock.Tick();

        Assert.Equal("0.0 Mbps", app.NetworkMetric("Download").ValueText);
        Assert.Equal("0.0 Mbps", app.NetworkMetric("Upload").ValueText);
        Assert.Null(app.NetworkMetric("Download").UnavailableReason);
    }

    [Fact]
    public void When_finding_the_active_adapters_fails_Network_shows_that_Sensors_could_not_be_read()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.AdapterLookupFails = true;

        app.Clock.Tick();

        Assert.Equal("—", app.NetworkMetric("Download").ValueText);
        Assert.Equal("Could not read sensors", app.NetworkMetric("Download").UnavailableReason);
        Assert.Equal("Could not read sensors", app.NetworkMetric("Upload").UnavailableReason);
        // Other Metrics are unaffected.
        Assert.Equal("57 °C", app.CpuMetric("Temperature").ValueText);
        // The Sensor source logs the failure with its exception; the core doesn't log it again.
        Assert.Empty(app.ErrorLog.Errors);
    }

    [Fact]
    public void When_an_active_adapter_has_no_value_Network_shows_a_dash_rather_than_a_partial_sum()
    {
        var app = TestApp.Start(SensorFixture.ElevatedWithPawnIo());
        app.Sensors.ActiveNetworkAdapters.Add(app.Sensors.HardwareIdentifierOf("Wi-Fi"));
        app.Sensors.SetOn("Wi-Fi", "Throughput", "Upload Speed", null);

        app.Clock.Tick();

        Assert.Equal("—", app.NetworkMetric("Upload").ValueText);
        Assert.Equal("Sensor reported no value", app.NetworkMetric("Upload").UnavailableReason);
    }
}
