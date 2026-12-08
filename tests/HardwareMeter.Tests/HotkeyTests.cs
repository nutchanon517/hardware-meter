using HardwareMeter.Core.Settings;

namespace HardwareMeter.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Shift+O", HotkeyModifiers.Ctrl | HotkeyModifiers.Shift, 0x4F, "Ctrl+Shift+O")]
    [InlineData(" shift + ctrl + o ", HotkeyModifiers.Ctrl | HotkeyModifiers.Shift, 0x4F, "Ctrl+Shift+O")]
    [InlineData("Alt+F12", HotkeyModifiers.Alt, 0x7B, "Alt+F12")]
    [InlineData("Win+Alt+7", HotkeyModifiers.Alt | HotkeyModifiers.Win, 0x37, "Alt+Win+7")]
    [InlineData("Control+PageUp", HotkeyModifiers.Ctrl, 0x21, "Ctrl+PageUp")]
    public void A_hotkey_is_read_in_any_order_and_case_and_written_in_one_way(
        string text, HotkeyModifiers modifiers, int virtualKey, string written)
    {
        Assert.True(Hotkey.TryParse(text, out var hotkey));

        Assert.Equal(modifiers, hotkey!.Modifiers);
        Assert.Equal(virtualKey, hotkey.VirtualKey);
        Assert.Equal(written, hotkey.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("O")]
    [InlineData("Shift+O")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+O+P")]
    [InlineData("Ctrl+Banana")]
    [InlineData("Ctrl++O")]
    [InlineData("Hyper+O")]
    public void A_hotkey_needs_Ctrl_Alt_or_Win_and_exactly_one_known_key(string text)
    {
        Assert.False(Hotkey.TryParse(text, out _));
    }

    [Fact]
    public void Keys_pressed_are_written_as_a_hotkey_is_whether_or_not_they_make_one()
    {
        Assert.Equal("Ctrl+Alt+Shift+Win+Escape",
            Hotkey.Format(HotkeyModifiers.Win | HotkeyModifiers.Shift | HotkeyModifiers.Alt | HotkeyModifiers.Ctrl, "Escape"));
        Assert.Equal("Shift+O", Hotkey.Format(HotkeyModifiers.Shift, "O"));
    }

    [Fact]
    public void The_default_hotkey_is_Ctrl_Shift_O()
    {
        Assert.Equal("Ctrl+Shift+O", new AppSettings().OverlayHotkey);
        Assert.True(Hotkey.TryParse(new AppSettings().OverlayHotkey, out _));
    }

    [Theory]
    [InlineData(0x4F, "O")]
    [InlineData(0x35, "5")]
    [InlineData(0x70, "F1")]
    [InlineData(0x87, "F24")]
    [InlineData(0x20, "Space")]
    [InlineData(0x10, null)]
    public void A_key_is_named_the_way_a_hotkey_writes_it(int virtualKey, string? name)
    {
        Assert.Equal(name, Hotkey.KeyName(virtualKey));
    }
}
