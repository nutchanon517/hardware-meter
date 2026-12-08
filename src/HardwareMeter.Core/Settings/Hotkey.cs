using System.Diagnostics.CodeAnalysis;

namespace HardwareMeter.Core.Settings;

/// <summary>The modifier keys of a hotkey, with the values Windows' RegisterHotKey takes.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x1,
    Ctrl = 0x2,
    Shift = 0x4,
    Win = 0x8,
}

/// <summary>
/// A global key combination such as Ctrl+Shift+O: modifiers and one key, by its Windows virtual-key code. It must
/// hold Ctrl, Alt or Win, so it never takes a key the user types (Shift+O is a capital O).
/// </summary>
public sealed record Hotkey(HotkeyModifiers Modifiers, int VirtualKey)
{
    private static readonly (HotkeyModifiers Modifier, string Name)[] ModifierNames =
    [
        (HotkeyModifiers.Ctrl, "Ctrl"),
        (HotkeyModifiers.Alt, "Alt"),
        (HotkeyModifiers.Shift, "Shift"),
        (HotkeyModifiers.Win, "Win"),
    ];

    private static readonly Dictionary<string, HotkeyModifiers> ModifiersByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = HotkeyModifiers.Ctrl,
        ["Control"] = HotkeyModifiers.Ctrl,
        ["Alt"] = HotkeyModifiers.Alt,
        ["Shift"] = HotkeyModifiers.Shift,
        ["Win"] = HotkeyModifiers.Win,
    };

    // Letters, digits, F1–F24 and the navigation keys: keys that read the same on every keyboard layout.
    private static readonly Dictionary<int, string> KeyNames = BuildKeyNames();

    private static readonly Dictionary<string, int> KeysByName =
        KeyNames.ToDictionary(k => k.Value, k => k.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Reads a hotkey such as "Ctrl+Shift+O", in any order and case. False unless it holds Ctrl, Alt or Win and
    /// exactly one known key.
    /// </summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Hotkey? hotkey)
    {
        hotkey = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var modifiers = HotkeyModifiers.None;
        int? key = null;
        foreach (var part in text.Split('+').Select(p => p.Trim()))
        {
            if (ModifiersByName.TryGetValue(part, out var modifier))
                modifiers |= modifier;
            else if (key is null && KeysByName.TryGetValue(part, out var virtualKey))
                key = virtualKey;
            else
                return false;
        }

        if (key is null || (modifiers & (HotkeyModifiers.Ctrl | HotkeyModifiers.Alt | HotkeyModifiers.Win)) == 0)
            return false;
        hotkey = new Hotkey(modifiers, key.Value);
        return true;
    }

    /// <summary>Why some text can't be a hotkey, as the user is told it.</summary>
    public static string Unusable(string? text) =>
        $"\"{text}\" can't be a hotkey. Hold Ctrl, Alt or Win with a letter, digit, F-key or navigation key.";

    /// <summary>The name a hotkey uses for a virtual key, such as "O" or "F12", or <c>null</c> for a key it can't use.</summary>
    public static string? KeyName(int virtualKey) => KeyNames.GetValueOrDefault(virtualKey);

    /// <summary>Ctrl, Alt, Shift and Win in that order, then the key: for example "Ctrl+Shift+O".</summary>
    public override string ToString() => Format(Modifiers, KeyName(VirtualKey) ?? $"0x{VirtualKey:X2}");

    /// <summary>
    /// Writes modifiers and a key name as a hotkey is written, such as "Ctrl+Shift+O", whether or not they make a
    /// usable hotkey: the Settings window uses it for whatever keys were pressed.
    /// </summary>
    public static string Format(HotkeyModifiers modifiers, string keyName) =>
        string.Join('+', ModifierNames.Where(m => modifiers.HasFlag(m.Modifier)).Select(m => m.Name).Append(keyName));

    private static Dictionary<int, string> BuildKeyNames()
    {
        var names = new Dictionary<int, string>
        {
            [0x20] = "Space",
            [0x21] = "PageUp",
            [0x22] = "PageDown",
            [0x23] = "End",
            [0x24] = "Home",
            [0x25] = "Left",
            [0x26] = "Up",
            [0x27] = "Right",
            [0x28] = "Down",
            [0x2D] = "Insert",
            [0x2E] = "Delete",
        };
        for (var c = '0'; c <= '9'; c++)
            names[c] = c.ToString();
        for (var c = 'A'; c <= 'Z'; c++)
            names[c] = c.ToString();
        for (var f = 1; f <= 24; f++)
            names[0x6F + f] = $"F{f}";
        return names;
    }
}
