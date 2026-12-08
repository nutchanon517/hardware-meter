using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace HardwareMeter.App;

/// <summary>The Dashboard window.</summary>
public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        UseDarkTitleBar();
    }

    // DWMWA_USE_IMMERSIVE_DARK_MODE, Windows 10 20H1 and later: matches the title bar to the dark theme.
    private const int UseImmersiveDarkMode = 20;

    private void UseDarkTitleBar()
    {
        var enabled = 1;
        // Cosmetic only: on failure the title bar stays light.
        _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, UseImmersiveDarkMode, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
