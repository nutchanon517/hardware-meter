# Hardware Meter

A Windows desktop app that shows the live status of this PC's hardware: how hard each part is working and how hot it is. Vocabulary is in [`CONTEXT.md`](CONTEXT.md) and decisions are in [`docs/adr/`](docs/adr/).

So far the Dashboard shows, refreshed every second:

- a CPU card with usage, package temperature, clock (the average of the core clocks) and power;
- a GPU card with usage, core temperature, memory junction temperature, VRAM used/total and power for the discrete GPU. The integrated GPU is never shown.

## Requirements

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- The PawnIO driver, for CPU temperature, clock and power: `winget install namazso.PawnIO`. Without it, those Metrics show "—" with the tooltip "PawnIO driver not installed".
- Node.js, only for the commit-message hooks (`npm install`)

## Build, test and run

```powershell
dotnet build
dotnet test
dotnet run --project src/HardwareMeter.App
```

The app asks for administrator rights on every launch (a UAC prompt), because reading CPU temperatures through PawnIO needs them (ADR-0002). If you start it from an unelevated terminal, `dotnet run` fails with "The requested operation requires elevation". In that case run the built executable instead, which shows the UAC prompt:

```powershell
.\src\HardwareMeter.App\bin\Debug\net10.0-windows\HardwareMeter.exe
```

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
