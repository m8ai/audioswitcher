using System.Text;

namespace AudioSwitcher;

/// <summary>A global keyboard shortcut such as Ctrl+Alt+F12.</summary>
public readonly record struct Hotkey(bool Ctrl, bool Alt, bool Shift, bool Win, Keys Key)
{
    public bool IsEmpty => Key == Keys.None;

    /// <summary>A hotkey needs at least one modifier, except for F13–F24 and media-style keys.</summary>
    public bool IsValid => !IsEmpty && (Ctrl || Alt || Shift || Win || (Key >= Keys.F13 && Key <= Keys.F24));

    public uint Modifiers =>
        (Alt ? 0x1u : 0) | (Ctrl ? 0x2u : 0) | (Shift ? 0x4u : 0) | (Win ? 0x8u : 0);

    public override string ToString()
    {
        if (IsEmpty)
            return "";
        var sb = new StringBuilder();
        if (Ctrl) sb.Append("Ctrl+");
        if (Alt) sb.Append("Alt+");
        if (Shift) sb.Append("Shift+");
        if (Win) sb.Append("Win+");
        sb.Append(KeyName(Key));
        return sb.ToString();
    }

    public static Hotkey Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return default;

        bool ctrl = false, alt = false, shift = false, win = false;
        var key = Keys.None;
        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl" or "control" or "strg": ctrl = true; break;
                case "alt": alt = true; break;
                case "shift": shift = true; break;
                case "win" or "windows": win = true; break;
                default:
                    key = ParseKey(raw);
                    break;
            }
        }
        return new Hotkey(ctrl, alt, shift, win, key);
    }

    private static string KeyName(Keys key) => key switch
    {
        >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
        >= Keys.NumPad0 and <= Keys.NumPad9 => "Num" + (key - Keys.NumPad0),
        Keys.Oemplus => "Plus",
        Keys.OemMinus => "Minus",
        Keys.Oemcomma => "Comma",
        Keys.OemPeriod => "Period",
        _ => key.ToString(),
    };

    private static Keys ParseKey(string name)
    {
        if (name.Length == 1 && char.IsDigit(name[0]))
            return Keys.D0 + (name[0] - '0');
        if (name.StartsWith("Num", StringComparison.OrdinalIgnoreCase) && name.Length == 4 && char.IsDigit(name[3]))
            return Keys.NumPad0 + (name[3] - '0');
        return name.ToLowerInvariant() switch
        {
            "plus" => Keys.Oemplus,
            "minus" => Keys.OemMinus,
            "comma" => Keys.Oemcomma,
            "period" => Keys.OemPeriod,
            _ => Enum.TryParse<Keys>(name, true, out var k) ? k : Keys.None,
        };
    }
}
