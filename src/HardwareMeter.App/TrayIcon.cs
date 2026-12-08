using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;
using Forms = System.Windows.Forms;

namespace HardwareMeter.App;

/// <summary>
/// The Tray icon: draws the <see cref="TrayViewModel"/>'s temperature into a notification-area icon and
/// offers Open Dashboard, Show/Hide Overlay, Settings and Exit, and shows the app's notifications. WPF has no
/// notification-area icon, so this uses Windows Forms' (ADR-0005).
/// </summary>
internal sealed class TrayIcon : INotifications, IDisposable
{
    private readonly TrayViewModel _tray;
    private readonly Dispatcher _dispatcher;
    private readonly Forms.NotifyIcon _icon;
    private readonly Font _defaultItemFont;
    private Icon? _drawn;
    private (string Text, TemperatureBand Band)? _drawnState;
    private int _redrawQueued;
    private bool _disposed;

    public TrayIcon(
        TrayViewModel tray, OverlayViewModel overlay, Dispatcher dispatcher, Action openDashboard, Action openSettings,
        Action exit)
    {
        _tray = tray;
        _dispatcher = dispatcher;

        var menu = new Forms.ContextMenuStrip();
        _defaultItemFont = new Font(menu.Font, System.Drawing.FontStyle.Bold);
        menu.Items.Add("Open Dashboard", null, (_, _) => openDashboard()).Font = _defaultItemFont;
        var overlayItem = menu.Items.Add("Show Overlay", null, (_, _) => overlay.Toggle());
        // Named for what a click will do, read as the menu opens.
        menu.Opening += (_, _) => overlayItem.Text = overlay.IsVisible ? "Hide Overlay" : "Show Overlay";
        menu.Items.Add("Settings", null, (_, _) => openSettings());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => exit());

        _icon = new Forms.NotifyIcon { ContextMenuStrip = menu };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                openDashboard();
        };

        Redraw();
        _icon.Visible = true;
        // Ticks arrive on a thread-pool thread; the icon is redrawn on the UI thread.
        _tray.PropertyChanged += OnTrayChanged;
    }

    // A tick changes up to three properties; they share one queued redraw rather than one each.
    private void OnTrayChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (Interlocked.Exchange(ref _redrawQueued, 1) == 0)
            _dispatcher.BeginInvoke(Redraw);
    }

    private void Redraw()
    {
        Volatile.Write(ref _redrawQueued, 0);
        if (_disposed)
            return;

        _icon.Text = Truncate(_tray.Tooltip);

        // The icon is only rebuilt when what it shows changes, not every second.
        var state = (_tray.TemperatureText, _tray.Band);
        if (state == _drawnState)
            return;
        var previous = _drawn;
        _drawn = Draw(state.TemperatureText, state.Band);
        _drawnState = state;
        _icon.Icon = _drawn;
        if (previous is not null)
            DestroyIcon(previous);
    }

    /// <summary>Shown as a Windows notification from the Tray icon. Call on the UI thread.</summary>
    public void Warn(string title, string text)
    {
        if (!_disposed)
            _icon.ShowBalloonTip(10_000, title, text, Forms.ToolTipIcon.Warning);
    }

    // NotifyIcon.Text throws above 127 characters. TrayViewModel stays well under; this keeps a longer
    // tooltip from crashing the app.
    private static string Truncate(string tooltip) => tooltip.Length <= 127 ? tooltip : tooltip[..127];

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _tray.PropertyChanged -= OnTrayChanged;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
        _defaultItemFont.Dispose();
        if (_drawn is not null)
            DestroyIcon(_drawn);
    }

    // The number in white or black on a rounded square of the band's colour, readable on light and dark taskbars.
    private static Icon Draw(string text, TemperatureBand band)
    {
        var (background, foreground) = band switch
        {
            TemperatureBand.Normal => (Color.FromArgb(0x2E, 0x7D, 0x32), Color.White),
            TemperatureBand.Warm => (Color.FromArgb(0xF9, 0xA8, 0x25), Color.Black),
            TemperatureBand.Hot => (Color.FromArgb(0xC6, 0x28, 0x28), Color.White),
            _ => (Color.FromArgb(0x61, 0x61, 0x61), Color.White),
        };

        var size = Forms.SystemInformation.SmallIconSize.Width;
        using var bitmap = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            using (var fill = new SolidBrush(background))
            using (var square = RoundedSquare(size, radius: size / 5f))
                g.FillPath(fill, square);

            // The largest bold font, down to 1 px, at which the text fits the icon's width.
            using var format = new StringFormat(StringFormat.GenericTypographic)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };
            var fontSize = size * 0.8f;
            Font font;
            while (true)
            {
                font = new Font("Segoe UI", fontSize, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
                if (fontSize <= 1 || g.MeasureString(text, font, PointF.Empty, format).Width <= size)
                    break;
                font.Dispose();
                fontSize -= 0.5f;
            }

            using (font)
            using (var brush = new SolidBrush(foreground))
                g.DrawString(text, font, brush, new RectangleF(0, 0, size, size), format);
        }

        return Icon.FromHandle(bitmap.GetHicon());
    }

    private static GraphicsPath RoundedSquare(int size, float radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(0, 0, d, d, 180, 90);
        path.AddArc(size - d, 0, d, d, 270, 90);
        path.AddArc(size - d, size - d, d, d, 0, 90);
        path.AddArc(0, size - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Icon.FromHandle doesn't own the handle from GetHicon, so each drawn icon is destroyed explicitly.
    private static void DestroyIcon(Icon icon)
    {
        var handle = icon.Handle;
        icon.Dispose();
        _ = DestroyIcon(handle);
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
