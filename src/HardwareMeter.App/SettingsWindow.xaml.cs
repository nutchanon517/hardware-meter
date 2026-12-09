using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using HardwareMeter.Core.Settings;
using HardwareMeter.Core.ViewModels;

namespace HardwareMeter.App;

/// <summary>The Settings window, opened from the Tray icon's menu. Its DataContext is a SettingsViewModel.</summary>
public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
    }

    // The hotkey box turns the keys pressed into text such as "Ctrl+Shift+O" for the SettingsViewModel, which
    // rejects a combination that can't be a hotkey. Modifiers alone wait for a key; Tab and Shift+Tab still move focus.
    private void OnHotkeyKeyDown(object sender, KeyEventArgs e)
    {
        // Alt combinations arrive as Key.System; dead keys and IME input carry the real key separately.
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key,
        };
        var modifiers = Keyboard.Modifiers;
        if (key == Key.Tab && (modifiers & ~ModifierKeys.Shift) == ModifierKeys.None)
            return;
        e.Handled = true;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.None or Key.ImeProcessed or Key.DeadCharProcessed)
            return;

        // WPF's ModifierKeys and HotkeyModifiers both use Windows' MOD_ values.
        var hotkeyModifiers = (HotkeyModifiers)(int)modifiers;
        var keyName = Hotkey.KeyName(KeyInterop.VirtualKeyFromKey(key)) ?? key.ToString();
        ((SettingsViewModel)DataContext).OverlayHotkey = Hotkey.Format(hotkeyModifiers, keyName);
    }

    // Enter applies the Thresholds, as Apply does.
    private void OnThresholdKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        e.Handled = true;
        ((SettingsViewModel)DataContext).ApplyThresholds();
    }

    // Space never reaches PreviewTextInput, so it is refused here.
    private void OnThresholdPreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = e.Key == Key.Space;

    // A Threshold field takes only a number: each keystroke is refused if the text it would make isn't one.
    private void OnThresholdTextInput(object sender, TextCompositionEventArgs e) =>
        e.Handled = !ThresholdViewModel.Accepts(Proposed((TextBox)sender, e.Text));

    private void OnThresholdPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(DataFormats.UnicodeText) is not string text
            || !ThresholdViewModel.Accepts(Proposed((TextBox)sender, text)))
            e.CancelCommand();
    }

    private void OnApplyThresholdsClick(object sender, RoutedEventArgs e) =>
        ((SettingsViewModel)DataContext).ApplyThresholds();

    private void OnResetThresholdsClick(object sender, RoutedEventArgs e) =>
        ((SettingsViewModel)DataContext).ResetThresholds();

    // The field's text once the input replaces its selection.
    private static string Proposed(TextBox box, string input) =>
        box.Text.Remove(box.SelectionStart, box.SelectionLength).Insert(box.SelectionStart, input);
}
