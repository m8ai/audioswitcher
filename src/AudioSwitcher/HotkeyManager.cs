using System.Runtime.InteropServices;

namespace AudioSwitcher;

/// <summary>Registers system-wide hotkeys and raises <see cref="Pressed"/> on the UI thread.</summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;

    private readonly Dictionary<int, Action> _actions = new();
    private int _nextId = 1;

    public HotkeyManager()
    {
        CreateHandle(new CreateParams());
    }

    /// <summary>Registers the hotkey. Returns false if the hotkey is invalid or already taken by another program.</summary>
    public bool Register(Hotkey hotkey, Action action)
    {
        if (!hotkey.IsValid)
            return false;
        var id = _nextId++;
        if (!RegisterHotKey(Handle, id, hotkey.Modifiers | MOD_NOREPEAT, (uint)hotkey.Key))
            return false;
        _actions[id] = action;
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _actions.Keys)
            UnregisterHotKey(Handle, id);
        _actions.Clear();
        _nextId = 1;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && _actions.TryGetValue(m.WParam.ToInt32(), out var action))
        {
            action();
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
