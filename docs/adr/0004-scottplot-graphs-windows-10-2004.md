# Draw graphs with ScottPlot, which sets the minimum Windows to 10 version 2004

The Dashboard graphs use ScottPlot.WPF rather than LiveCharts2: it is stable and MIT-licensed, it draws hundreds of points cheaply, and a NaN value breaks a line into a gap, which is how Recent history shows ticks where a Metric couldn't be read. ScottPlot.WPF draws through SkiaSharp.Views.WPF, whose only .NET build targets Windows 10 version 2004 (10.0.19041). So the app now targets `net10.0-windows10.0.19041.0` instead of `net10.0-windows`. We chose this over running SkiaSharp's .NET Framework build under compatibility mode (suppressing NU1701), which works today but isn't supported.

## Consequences

- Hardware Meter needs Windows 10 version 2004 or later. This PC runs Windows 11, so nothing changes for its one user.
- The Windows SDK projection (Microsoft.Windows.SDK.NET.dll, about 25 MB) ships with the app.
- ScottPlot.WPF also brings in OpenTK for its OpenGL control, which the app doesn't use.
- The graphs' ViewModels stay library-free in Core. Only the App's `HistoryGraph` control knows about ScottPlot, so switching libraries only means rewriting that one control.
