using System.ComponentModel;
using System.Runtime.InteropServices;

namespace AudioSwitcher.UI;

/// <summary>A text box that records a key combination instead of text. Backspace or Delete clears it.</summary>
public sealed class HotkeyBox : TextBox
{
    private Hotkey _hotkey;

    public event EventHandler? HotkeyChanged;

    public HotkeyBox()
    {
        ShortcutsEnabled = false;
        Cursor = Cursors.Hand;
        UpdateText();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Hotkey Hotkey
    {
        get => _hotkey;
        set
        {
            _hotkey = value;
            UpdateText();
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (_hotkey.IsEmpty)
            Text = Strings.PressKeys;
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        UpdateText();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Let Tab move focus as usual; capture everything else (incl. Alt combos).
        var key = keyData & Keys.KeyCode;
        if (key == Keys.Tab && (keyData & Keys.Modifiers) == 0)
            return base.ProcessCmdKey(ref msg, keyData);
        HandleKey(keyData);
        return true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e) => e.Handled = true;

    private void HandleKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        var mods = keyData & Keys.Modifiers;

        if (mods == 0 && key is Keys.Back or Keys.Delete or Keys.Escape)
        {
            SetAndNotify(default);
            return;
        }

        if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.None)
            return;

        var win = IsDown(0x5B) || IsDown(0x5C);
        SetAndNotify(new Hotkey(
            (mods & Keys.Control) != 0,
            (mods & Keys.Alt) != 0,
            (mods & Keys.Shift) != 0,
            win,
            key));
    }

    private void SetAndNotify(Hotkey hotkey)
    {
        Hotkey = hotkey;
        if (Focused && hotkey.IsEmpty)
            Text = Strings.PressKeys;
        SelectionStart = Text.Length;
        HotkeyChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateText() => Text = _hotkey.IsEmpty ? Strings.None : _hotkey.ToString();

    private static bool IsDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
}
