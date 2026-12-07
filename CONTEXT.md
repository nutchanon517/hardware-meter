# Hardware Meter

A Windows desktop app that shows the live status of this PC's hardware: how hard each part is working and how hot it is.

## Language

### Data

**Component**:
A physical part of the PC that the app monitors: CPU, GPU, RAM, Disk or Network.
_Avoid_: Device, hardware (as a noun for one part)

**Metric**:
One named, stable quantity the user sees for a Component, such as CPU temperature or GPU usage; it may combine several Sensors.
_Avoid_: Sensor, stat, counter

**Reading**:
The value of one Metric at one moment.
_Avoid_: Sample, data point, value

**Sensor**:
A raw measurement source exposed by the hardware library, named differently on each machine; only Metrics are shown to the user.
_Avoid_: Metric (they are not the same thing)

**Recent history**:
The last 10 minutes of Readings for every Metric, kept only while the app runs and lost when it closes.
_Avoid_: Log, history database

### Views

**Dashboard**:
The main window, with one card per Component showing its Metrics and their Recent history.
_Avoid_: Main screen, home page

**Tray icon**:
The app's icon in the Windows notification area, showing the current CPU temperature; it stays when the Dashboard is closed.
_Avoid_: System tray app, taskbar icon

**Overlay**:
A small always-on-top, click-through panel of a fixed set of Metrics, pinned to a screen corner over other apps such as a borderless game.
_Avoid_: OSD, HUD, widget
