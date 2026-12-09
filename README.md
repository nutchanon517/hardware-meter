# Hardware Meter

A Windows desktop app that shows the live status of this PC's hardware: how hard each part is working and how hot it is. Vocabulary is in [`CONTEXT.md`](CONTEXT.md) and decisions are in [`docs/adr/`](docs/adr/).

The Dashboard shows one card per Component, refreshed every second:

- CPU: usage, package temperature, clock (the average of the core clocks) and power;
- GPU: usage, core temperature, memory junction temperature, VRAM used/total and power for the discrete GPU. The integrated GPU is never shown;
- RAM: used/total and usage;
- Disk: used/total space, read and write speed and temperature of the disk that holds Windows. Space is for the whole disk, including its recovery and EFI partitions;
- Network: download and upload speed in Mbps, summed over the physical adapters that are connected. Virtual adapters such as VPN tunnels and WSL's switch are left out, since their traffic also passes through a physical adapter. With no adapter connected it shows 0 Mbps.

The Tray icon shows the CPU package temperature, green below 70 °C, yellow from 70 °C to 85 °C and red above 85 °C, or a grey "—" when it can't be read. Hover over it for CPU, GPU and RAM at a glance; click it to open the Dashboard. Closing the Dashboard only hides it: monitoring and the Tray icon keep running. Choose Exit on the Tray icon's menu to quit.

Sizes are in binary units (GB = 1024³ bytes, MB/s = 1024² bytes per second), as Task Manager shows them.

## Requirements

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), the version pinned in `global.json` or a later patch of it
- The PawnIO driver, for CPU temperature, clock and power: `winget install namazso.PawnIO`. Without it, those Metrics show "—" with the tooltip "PawnIO driver not installed".
- Node.js, only for the commit-message hooks (`npm install`)

## Build, test and run

```powershell
dotnet build
dotnet test
dotnet run --project src/HardwareMeter.App
```

Package versions are locked in each project's `packages.lock.json`. After adding or changing a package, commit the updated lock files too: CI restores in locked mode and fails if they don't match.

The app asks for administrator rights on every launch (a UAC prompt), because reading CPU temperatures through PawnIO needs them (ADR-0002). If you start it from an unelevated terminal, `dotnet run` fails with "The requested operation requires elevation". In that case run the built executable instead, which shows the UAC prompt:

```powershell
.\src\HardwareMeter.App\bin\Debug\net10.0-windows10.0.19041.0\HardwareMeter.exe
```

## Installer

The installer is built with [Inno Setup 6](https://jrsoftware.org/isinfo.php) (ADR-0003). From a clean checkout, with the .NET 10 SDK and Inno Setup installed (`winget install JRSoftware.InnoSetup`):

```powershell
.\installer\build.ps1
```

It publishes the app self-contained for win-x64, so the target PC doesn't need .NET, and writes `artifacts\installer\HardwareMeter-<version>-setup.exe`. The version is `<Version>` in `src\HardwareMeter.App\HardwareMeter.App.csproj`. Raise it for each release.

The installer:

- installs the app to `Program Files\Hardware Meter` with a Start menu shortcut, then runs `winget install namazso.PawnIO`. If winget isn't available or the install fails, it explains why and offers to open PawnIO's official site, [pawnio.eu](https://pawnio.eu/);
- upgrades in place when run over an older version, keeping the settings and the Start-with-Windows task. A running copy of the app must be closed first; the installer asks;
- has an uninstaller that removes the app, the Start-with-Windows scheduled task and `%LOCALAPPDATA%\HardwareMeter` (settings and logs). It leaves PawnIO installed, since other tools may share it.

To release, raise `<Version>`, merge, then push a matching tag (`git tag v1.2.3` then `git push origin v1.2.3`). The Release workflow tests and builds the installer from that tag, attests its provenance, and attaches it to a draft release. The draft's notes list the `feat:` and `fix:` pull requests since the previous tag, under "What's new" and "Fixed" (`.github/scripts/release-notes.ps1`); other types are left out. Reword them for users and publish the draft yourself: a published release can't be changed.

Before publishing a release, check by hand: install on a PC without PawnIO (PawnIO gets installed and CPU temperatures show), install with winget missing (the message and link appear), install a higher version over the old one (settings kept), and uninstall (the app, the `HardwareMeter` task and the settings are gone, and PawnIO is still listed in `winget list namazso.PawnIO`).

## Troubleshooting

A Metric that can't be read shows "—"; hover over it to see why. Errors, such as the PawnIO driver failing to load, are written to a daily log file in `%LOCALAPPDATA%\HardwareMeter\logs` (`hardwaremeter-yyyy-MM-dd.log`). Files older than 7 days are deleted.

## Layout

| Project | What it is |
|---|---|
| `src/HardwareMeter.Core` | Monitoring core, Metric catalogue, Clock and ViewModels. No WPF and no hardware access. |
| `src/HardwareMeter.Sensors` | The Sensor source: the only project that references LibreHardwareMonitorLib. |
| `src/HardwareMeter.App` | The WPF app and composition root. |
| `tests/HardwareMeter.Tests` | xUnit tests. They replace the Sensor source with a fake fed from a real-Sensor fixture captured on this PC, and the Clock with a manually advanced one, then assert on the ViewModels. |

## Commits

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/) and are checked by commitlint, locally through husky and in CI on every pull request.

## License

Hardware Meter is MIT-licensed (see [`LICENSE`](LICENSE)). It uses LibreHardwareMonitorLib (MPL-2.0) and its dependencies (MPL-2.0, Apache-2.0 and MIT), all unmodified. Third-party notices and license texts are in [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt).
