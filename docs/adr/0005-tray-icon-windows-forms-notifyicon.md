# Draw the Tray icon with Windows Forms' NotifyIcon

WPF has no notification-area icon of its own. ADR-0001 counted on WPF's tray-icon libraries, but the Tray icon only needs an icon redrawn every second, a tooltip and a two-item menu, which Windows Forms' `NotifyIcon` does with no extra package. So the App project sets `UseWindowsForms` and the Tray icon draws its number into a bitmap with System.Drawing, rather than taking a dependency such as H.NotifyIcon.Wpf.

## Consequences

- The App project references Windows Forms. Its implicit `System.Windows.Forms` and `System.Drawing` usings are removed, because their types (Application, Color...) clash with WPF's; `TrayIcon` names them explicitly.
- The menu is a Windows Forms `ContextMenuStrip`, so it doesn't share the Dashboard's dark WPF styles.
- Each drawn icon is a GDI handle that must be destroyed explicitly, which `TrayIcon` does when it replaces or disposes one.
- The tooltip is capped at 127 characters by the notification area.
- Only `TrayIcon` knows about Windows Forms; the `TrayViewModel` in Core stays library-free.
