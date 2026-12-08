using System.Windows;

namespace HardwareMeter.App;

/// <summary>The Settings window, opened from the Tray icon's menu. Its DataContext is a SettingsViewModel.</summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
    }
}
