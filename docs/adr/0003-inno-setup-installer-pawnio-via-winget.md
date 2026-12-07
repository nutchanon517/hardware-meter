# Ship an Inno Setup installer that installs PawnIO through winget

The app needs the PawnIO driver (ADR-0002), so it ships as an Inno Setup installer that runs `winget install namazso.PawnIO` instead of bundling PawnIO's own setup. We could not confirm that PawnIO's license allows redistributing its installer, and winget fetches the official build and checks its hash. MSIX was ruled out because its sandbox cannot run a driver installer or create an elevated scheduled task.

## Consequences

- If winget is missing, the installer cannot install PawnIO; it tells the user and links to the official download.
- Uninstalling the app leaves PawnIO in place, since other tools (such as FanControl) may share it. The scheduled task and the app's settings are removed.
