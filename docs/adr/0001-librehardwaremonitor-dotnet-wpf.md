# Read sensors with LibreHardwareMonitorLib, so the app is C#/.NET 10 + WPF

Hardware Meter reads every sensor (CPU, GPU, RAM, disk, network) through LibreHardwareMonitorLib 0.9.6 instead of stitching together WMI, performance counters and vendor SDKs, because one library covers temperatures and loads for this machine's Intel 12th gen CPU, NVIDIA RTX GPU, NVMe SSD and MSI board sensors. The library is .NET-only, which fixes the language to C#; we target .NET 10 (LTS to Nov 2028; .NET 8 is out of support) and build the UI in WPF for its mature tray-icon and real-time charting libraries.

## Consequences

- The app is Windows-only.
- LibreHardwareMonitorLib is MPL-2.0: consume it unmodified from NuGet; any change to its own source files must be published.
- Low-level sensors go through the PawnIO driver, which is installed separately once with admin rights (see ADR-0002).
- One exception: physical memory (RAM used, available and load) is read from Windows with `GlobalMemoryStatusEx`, in the same shape as the library's "Total Memory" Sensors. When the app is elevated, the library's Memory group also probes every RAM module's SPD chip over SMBus for temperatures. That took about 4.4 seconds on every start, and the library has no setting to skip it. The app never showed those temperatures.
