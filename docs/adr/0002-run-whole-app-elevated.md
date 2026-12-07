# Run the whole app elevated instead of splitting out an admin service

Reading CPU and board temperatures through LibreHardwareMonitorLib needs the PawnIO driver, which needs admin rights, so the app's manifest requests elevation (a UAC prompt on every launch). We chose this over a separately installed admin Windows Service plus an unelevated UI because the app is for one user on one machine, and the service split adds an installer, IPC and a second process to keep alive.

## Consequences

- Sensor reading stays behind its own boundary, separate from the UI, so moving it into a service later does not mean rewriting it.
- Auto-start with Windows cannot use the Run registry key (elevated apps are blocked there); it needs a scheduled task with "run with highest privileges".
