# Sensor dump findings (#3)

Throwaway prototype for #3. `SensorDump/` dumps every Sensor that LibreHardwareMonitorLib 0.9.6 reports on this PC (i7-12700K, RTX 5070 + UHD 770, WD NVMe `WDS100T1X0E`, MSI PRO Z690-A, Corsair DDR4) on .NET 10.0.404 with PawnIO 2.2.0.

Run it with `dotnet run -c Release --project SensorDump -- fixtures/<name>.json <label>`. Each dump does two updates one second apart, so load and throughput Sensors have values.

## Fixtures

| File | Elevated | PawnIO | Sensors |
|---|---|---|---|
| `fixtures/1-unelevated.json` | no | not installed | 355 |
| `fixtures/2-elevated-no-pawnio.json` | yes | not installed | 374 |
| `fixtures/3-elevated-pawnio.json` | yes | 2.2.0 | 471 |
| `fixtures/4-unelevated-pawnio.json` | no | 2.2.0 | 355 |

Use `3-elevated-pawnio.json` as the real-Sensor fixture for the app, since the app always runs elevated (ADR-0002). Use `2-elevated-no-pawnio.json` for the "PawnIO missing" tests.

The JSON contains `NaN` literals (Network Utilization on disconnected adapters). Load it with `JsonNumberHandling.AllowNamedFloatingPointLiterals`.

The full `GetReport()` output is written next to each dump as `*.report.txt`. It is gitignored because it contains the motherboard serial and other SMBIOS data, and this repo is public.

## Metric mapping

Units are as LibreHardwareMonitorLib reports them. Sensors are matched by hardware type + Sensor type + Sensor name.

The table has 17 rows: each used/total pair is one row, and read/write and download/upload are separate rows. #1 says "18 Metrics" but doesn't list them. The Metric catalogue built in #4/#6/#7 should fix the count; one of the used/total pairs is probably meant as two Metrics.

**GB and MB bases are mixed in LibreHardwareMonitorLib.** RAM `Memory Used + Memory Available` = 31.73, which matches the 32 GiB installed (binary). VRAM `GPU Memory Total` = 12227 on a 12 GiB card, so it is MiB (binary). Disk `Total Space` = 1000.2 matches the disk's 1,000,204,886,016 bytes, so it is decimal GB. The app should pick one display convention, probably binary GB to match Task Manager, and convert disk values from bytes.

| Component | Metric | Sensor(s) (hardware type / Sensor type / name) | Raw unit → shown | Needs |
|---|---|---|---|---|
| CPU | Usage | `Cpu` / Load / `CPU Total` | % | — |
| CPU | Package temperature | `Cpu` / Temperature / `CPU Package` | °C | elevation + PawnIO |
| CPU | Clock | mean of `Cpu` / Clock / `P-Core #n` and `E-Core #n` (12 Sensors; exclude `Bus Speed`) | MHz → GHz | elevation + PawnIO |
| CPU | Power | `Cpu` / Power / `CPU Package` | W | elevation + PawnIO |
| GPU | Usage | `GpuNvidia` / Load / `GPU Core` | % | — |
| GPU | Core temperature | `GpuNvidia` / Temperature / `GPU Core` | °C | — |
| GPU | **Hotspot temperature** | **none: no hotspot Sensor exists on the RTX 5070** | — | can't be read |
| GPU | VRAM used / total | `GpuNvidia` / SmallData / `GPU Memory Used`, `GPU Memory Total` | MiB → GB | — |
| GPU | Power | `GpuNvidia` / Power / `GPU Package` | W | — |
| RAM | Used / total | `Memory` hardware `Total Memory`: Data / `Memory Used`; total = `Memory Used` + `Memory Available` (there is no total Sensor) | GiB | — |
| RAM | Usage | `Memory` hardware `Total Memory`: Load / `Memory` | % | — |
| Disk | Used / total | `Storage` / Data / `Total Space`, `Free Space` (or `Load / Used Space` %) | GB (decimal) | elevation |
| Disk | Read speed | `Storage` / Throughput / `Read Rate` | B/s → MB/s | elevation |
| Disk | Write speed | `Storage` / Throughput / `Write Rate` | B/s → MB/s | elevation |
| Disk | Temperature | `Storage` / Temperature / `Composite Temperature` | °C | elevation |
| Network | Download | sum of `Network` / Throughput / `Download Speed` over active adapters (see below) | B/s → Mbps (×8 / 10⁶) | — |
| Network | Upload | sum of `Network` / Throughput / `Upload Speed` over active adapters | B/s → Mbps | — |

## What elevation and PawnIO change

- **Unelevated** (with or without PawnIO): CPU package temperature and all core clocks are `null`. CPU power reads **`0`, not `null`**. There is no `Storage` hardware at all, so the four Disk Metrics have no Sensor. GPU, RAM and Network all work.
- **Elevated, no PawnIO**: the Disk Metrics appear. CPU temperature and clock are still `null`, and CPU power is still `0`. `SuperIO` (motherboard) and DIMM temperatures are absent; v1 doesn't use them.
- **Elevated with PawnIO**: 16 of the 17 rows have values; the exception is GPU hotspot, which has no Sensor in any run. Motherboard (`Nuvoton NCT6687D`) and DIMM Sensors also appear.

**How a missing driver shows up:** LibreHardwareMonitorLib raises no error and writes nothing. The CPU Sensors still exist, but they read `null` (temperature, clock) or `0` (power). The only signal is `LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled == false`, which the Sensor source has to report. `IsInstalled` is `true` even when the process is unelevated, and `PawnIo.Version` gives the version (`2.2.0.0`). So the reasons are:

- PawnIO not installed → **"PawnIO driver not installed"**, for CPU temperature, clock and power.
- Installed but not elevated → CPU and Disk Metrics unavailable. In practice ADR-0002 rules this out, so it should never happen.
- **Not captured: PawnIO installed but failing to load.** None of the runs shows this, so it's unknown whether `IsInstalled` stays `true` while the values go `null`. #5 needs a reason for this case (for example "PawnIO driver failed to load", when `IsInstalled` is true but the CPU temperature is `null`) and should log it.

## Surprises that affect later tickets

1. **GPU hotspot can't be read (#1, #6).** The RTX 5070 exposes only `GPU Core` and `GPU Memory Junction` temperatures. This is probably the reported removal of hotspot from RTX 50-series drivers, but that wasn't verified here; the fixtures only show the Sensor is absent. Options: drop the Metric, replace it with `GPU Memory Junction`, or keep it as a permanent "—" ("No sensor found").
2. **CPU power is `0`, not `null`, without PawnIO (#5, #6).** The mapping must treat CPU power as unavailable when PawnIO is missing, not trust a 0 W reading.
3. **Network adapters are listed several times (#7).** Every NIC also appears as its filter-driver layers (`Ethernet 5-QoS Packet Scheduler-0000`, `-WFP 802.3 MAC Layer LightWeight Filter-0000`, …), each with its own GUID and the same throughput. Naively summing all `Network` hardware counts this PC's traffic four times. The dumps don't record which adapters are up. A separate `Get-NetAdapter` check at dump time showed only `Ethernet 5` (Intel I225-V) and `Tailscale` up. Tailscale is a tunnel whose traffic probably also passes through `Ethernet 5`, so including it may double-count; this is untested (Tailscale read 0 B/s during the dump). Only one adapter carried traffic, so the fixture can't show summing two real adapters; #7's test for that needs a hand-edited snapshot. Suggested rule (untested): the Sensor source tags each network hardware item as active when its GUID matches a `NetworkInterface` that is `Up` and is not `Tunnel`/`Loopback`. Filter layers don't match, so they drop out. **Update (#7): this rule doesn't work.** On .NET 10, `NetworkInterface` lists every filter layer as its own interface, `Up`, with the GUID the library uses, so they all match. The app instead reads `GetIfTable2` and keeps interfaces flagged `HardwareInterface` and not `FilterInterface` whose status is up; on this PC that is only `Ethernet 5`.
4. **Disk space is for the whole physical disk, not C: (#7).** `Total Space` is 1000.2 GB and `Free Space` 145.9 GB for the NVMe. The C: volume is 998.8 GB with 145.2 GB free, because recovery and EFI partitions are included. The values are close on this PC. If the spec means the C: volume exactly, read it from `DriveInfo` in the Sensor source.
5. **Sensor identifiers are not unique.** `/gpu-nvidia/0/load/3` is used by both `GPU Bus` and `GPU Memory` Load. Don't key Sensors by identifier alone.
6. **`/vram/...` is Windows virtual memory, not GPU VRAM.** The `Memory` hardware `Virtual Memory` uses `/vram/` identifiers. Use `Total Memory` (`/ram/...`) for RAM.
7. **The integrated GPU is easy to exclude.** It is hardware type `GpuIntel` (`Intel(R) UHD Graphics 770`); filter on `GpuNvidia`/`GpuAmd`.
8. **SourceLink fails in this repo.** The repo uses SHA-256 object IDs, which .NET 10 SourceLink rejects with `SourceRoot.RevisionId ... is not a valid commit hash`. Set `EnableSourceControlManagerQueries=false` and `EnableSourceLink=false`, as in `SensorDump.csproj` (or put them in a `Directory.Build.props` for the app in #4).
