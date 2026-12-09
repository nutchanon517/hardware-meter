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

**Threshold**:
A value at which a Metric's Reading moves into a higher Band, a Reading exactly at it included: each such Metric has one for Warm and one for Hot, which the user can change. Only temperatures and usage percentages have Thresholds.
_Avoid_: Limit, alert level

**Band**:
How high a Reading is against its Metric's Thresholds: Normal, Warm or Hot, or Unavailable when it has no value. The Dashboard, the Overlay and the Tray icon all show the same Band for the same Reading.
_Avoid_: Status (the app's whole purpose is "status"), alert, level

**Recent history**:
The last 10 minutes of Readings for every Metric, kept only while the app runs and lost when it closes.
_Avoid_: Log, history database

### Views

**Dashboard**:
The main window, with one card per shown Component; it is either in Overview or in Focus.
_Avoid_: Main screen, home page

**Component filter**:
The user's choice of which Components the Dashboard shows; remembered between runs.
_Avoid_: Item filter, visibility settings

**Overview**:
The Dashboard showing every Component the Component filter lets through, even just one, each card with only its Metrics' current values; a card's Detail is hidden until the user opens it.
_Avoid_: Multi view, grid view

**Focus**:
A page of its own showing one Component, always with its Detail; reached only by opening a card from Overview, and left with Back.
_Avoid_: Single view, detail page

**Layout**:
How the Dashboard arranges its content for the window's current size: Compact, Vertical, Horizontal or Full. Chosen by the window's size alone, never by the user.
_Avoid_: Mode, view (Overview and Focus are not Layouts)

**Compact**:
The Layout for a small window: a single Component only, the Compact Component in Overview and the focused one in Focus.
_Avoid_: Mini mode, widget

**Compact Component**:
The one Component Compact shows in Overview, picked from a dropdown in Compact itself, whether or not the Component filter shows it; CPU until the user picks one. Remembered between runs.
_Avoid_: Pinned Component, favourite

**Detail**:
The graphs and other visualisations of a Component's Recent history, beyond its current values.
_Avoid_: Expanded card, function

**Tray icon**:
The app's icon in the Windows notification area, showing the current CPU temperature; it stays when the Dashboard is closed.
_Avoid_: System tray app, taskbar icon

**Overlay**:
A small always-on-top, click-through panel of a fixed set of Metrics, pinned to a screen corner over other apps such as a borderless game.
_Avoid_: OSD, HUD, widget
