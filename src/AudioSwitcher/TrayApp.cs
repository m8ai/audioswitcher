using System.Diagnostics;
using System.Reflection;
using AudioSwitcher.CoreAudio;
using AudioSwitcher.UI;

namespace AudioSwitcher;

/// <summary>The tray icon, its menu and the hotkeys.</summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly AudioDeviceService _audio;
    private readonly HotkeyManager _hotkeys = new();
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new();
    private readonly Control _uiThread = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 300 };
    private Settings _settings;
    private SettingsForm? _settingsForm;
    private Font? _boldFont;
    private string _tooltip = "";

    private static readonly MethodInfo? ShowContextMenuMethod =
        typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);

    public TrayApp(AudioDeviceService audio)
    {
        _audio = audio;
        _settings = Settings.Load();
        _uiThread.CreateControl();
        _ = _uiThread.Handle;

        _menu.Opening += (_, _) => BuildMenu();
        _menu.ShowImageMargin = false;
        _menu.ShowCheckMargin = true;

        _tray = new NotifyIcon
        {
            Icon = LoadAppIcon(SystemInformation.SmallIconSize.Width),
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.MouseClick += OnTrayClick;
        _tray.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && _settings.DoubleClickCyclesOutput)
                Cycle(DeviceKind.Output);
        };

        // Device notifications arrive on a COM thread and often in bursts:
        // hop to the UI thread and coalesce them.
        _refreshTimer.Tick += (_, _) =>
        {
            _refreshTimer.Stop();
            UpdateTooltip();
        };
        _audio.DevicesChanged += (_, _) =>
        {
            try
            {
                if (_uiThread.IsHandleCreated)
                    _uiThread.BeginInvoke(new Action(() => { _refreshTimer.Stop(); _refreshTimer.Start(); }));
            }
            catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
            {
                // The app is shutting down; an exception here would end the process on a COM thread.
            }
        };

        RegisterHotkeys(showErrors: true);
        UpdateTooltip();
    }

    private static readonly Dictionary<int, Icon> Icons = new();

    /// <summary>The app icon at the given size, loaded once and shared.</summary>
    public static Icon LoadAppIcon(int size)
    {
        if (Icons.TryGetValue(size, out var icon))
            return icon;
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AudioSwitcher.app.ico");
        icon = stream is null ? SystemIcons.Application : new Icon(stream, size, size);
        Icons[size] = icon;
        return icon;
    }

    private void OnTrayClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        // NotifyIcon only opens the menu on right click; reuse its private helper
        // so the menu is positioned and focused exactly like the right-click one.
        ShowContextMenuMethod?.Invoke(_tray, null);
    }

    private void BuildMenu()
    {
        // Clear() alone keeps the old items (and their handlers) alive until the next GC.
        for (var i = _menu.Items.Count - 1; i >= 0; i--)
            _menu.Items[i].Dispose();
        _menu.Items.Clear();
        AddDeviceSection(DeviceKind.Output, Strings.Output);
        _menu.Items.Add(new ToolStripSeparator());
        AddDeviceSection(DeviceKind.Input, Strings.Input);
        _menu.Items.Add(new ToolStripSeparator());

        _menu.Items.Add(new ToolStripMenuItem(Strings.Settings, null, (_, _) => ShowSettings()));
        _menu.Items.Add(new ToolStripMenuItem(Strings.SoundSettings, null, (_, _) => OpenSoundSettings()));
        var autostart = new ToolStripMenuItem(Strings.StartWithWindows) { Checked = SafeAutostartEnabled() };
        autostart.Click += (_, _) => ToggleAutostart();
        _menu.Items.Add(autostart);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem(Strings.Exit, null, (_, _) => ExitThread()));
    }

    private void AddDeviceSection(DeviceKind kind, string title)
    {
        var header = new ToolStripLabel(title)
        {
            Font = BoldFont,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(0, 2, 0, 2),
        };
        _menu.Items.Add(header);

        IReadOnlyList<AudioDevice> devices;
        try
        {
            devices = _audio.GetDevices(kind);
        }
        catch (Exception)
        {
            devices = Array.Empty<AudioDevice>();
        }

        if (devices.Count == 0)
        {
            _menu.Items.Add(new ToolStripMenuItem(Strings.NoDevices) { Enabled = false });
            return;
        }

        foreach (var device in devices)
        {
            var item = new ToolStripMenuItem(_settings.DisplayName(device))
            {
                Checked = device.IsDefault,
                ToolTipText = device.Name,
                ShortcutKeyDisplayString = _settings.DeviceHotkeys.GetValueOrDefault(device.Id, ""),
            };
            if (device.IsDefault)
                item.Font = BoldFont;
            var id = device.Id;
            item.Click += (_, _) => Switch(id, kind);
            _menu.Items.Add(item);
        }
    }

    // One shared bold font instead of a new GDI font for every menu item on every open.
    private Font BoldFont => _boldFont ??= new Font(_menu.Font, FontStyle.Bold);

    private void Switch(string deviceId, DeviceKind kind)
    {
        try
        {
            _audio.SetDefault(deviceId, _settings.AlsoSetCommunicationsDevice);
            var device = _audio.GetDevices(kind).FirstOrDefault(d => d.Id == deviceId);
            if (device is not null && _settings.ShowNotifications)
            {
                var label = kind == DeviceKind.Output ? Strings.Output : Strings.Input;
                _tray.ShowBalloonTip(1500, $"{label}: {Strings.SwitchedTo}", _settings.DisplayName(device), ToolTipIcon.None);
            }
        }
        catch (Exception ex)
        {
            _tray.ShowBalloonTip(3000, Strings.SwitchFailed, ex.Message, ToolTipIcon.Error);
        }
        UpdateTooltip();
    }

    private void Cycle(DeviceKind kind)
    {
        var next = DeviceCycle.Next(_audio.GetDevices(kind), _settings.ExcludedFromCycle);
        if (next is not null)
            Switch(next.Id, kind);
    }

    private void SwitchToSpecific(string deviceId)
    {
        foreach (var kind in new[] { DeviceKind.Output, DeviceKind.Input })
        {
            if (_audio.GetDevices(kind).Any(d => d.Id == deviceId))
            {
                Switch(deviceId, kind);
                return;
            }
        }
        if (_settings.ShowNotifications)
            _tray.ShowBalloonTip(2500, "AudioSwitcher", Strings.DeviceMissing, ToolTipIcon.Warning);
    }

    private void RegisterHotkeys(bool showErrors)
    {
        _hotkeys.UnregisterAll();
        var failed = new List<string>();

        void Add(string? text, Action action)
        {
            var hotkey = Hotkey.Parse(text);
            if (hotkey.IsEmpty)
                return;
            if (!_hotkeys.Register(hotkey, action))
                failed.Add(hotkey.ToString());
        }

        Add(_settings.CycleOutputHotkey, () => Cycle(DeviceKind.Output));
        Add(_settings.CycleInputHotkey, () => Cycle(DeviceKind.Input));
        foreach (var entry in _settings.DeviceHotkeys)
        {
            var id = entry.Key;
            Add(entry.Value, () => SwitchToSpecific(id));
        }

        if (showErrors && failed.Count > 0)
            _tray.ShowBalloonTip(5000, "AudioSwitcher", $"{Strings.HotkeysInUse} {string.Join(", ", failed)}", ToolTipIcon.Warning);
    }

    private void ShowSettings()
    {
        if (_settingsForm is not null)
        {
            _settingsForm.Activate();
            return;
        }

        var devices = _audio.GetDevices(DeviceKind.Output).Concat(_audio.GetDevices(DeviceKind.Input));
        // Global hotkeys would swallow the keys while the user records new ones.
        _hotkeys.UnregisterAll();
        using (_settingsForm = new SettingsForm(_settings, devices))
        {
            if (_settingsForm.ShowDialog() == DialogResult.OK)
            {
                _settings = _settingsForm.Result;
                try
                {
                    _settings.Save();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"{Strings.SaveFailed}\n\n{ex.Message}", "AudioSwitcher", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (_settingsForm.AutostartChecked != SafeAutostartEnabled())
                    SetAutostart(_settingsForm.AutostartChecked);
            }
        }
        _settingsForm = null;
        RegisterHotkeys(showErrors: true);
        UpdateTooltip();
    }

    private void ToggleAutostart() => SetAutostart(!SafeAutostartEnabled());

    private void SetAutostart(bool enabled)
    {
        try
        {
            Autostart.Set(enabled);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "AudioSwitcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static bool SafeAutostartEnabled()
    {
        try
        {
            return Autostart.IsEnabled;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void OpenSoundSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:sound") { UseShellExecute = true });
        }
        catch (Exception)
        {
            Process.Start(new ProcessStartInfo("control.exe", "mmsys.cpl") { UseShellExecute = true });
        }
    }

    private void UpdateTooltip()
    {
        string Describe(DeviceKind kind)
        {
            try
            {
                var d = _audio.GetDefault(kind);
                return d is null ? "–" : _settings.DisplayName(d);
            }
            catch (Exception)
            {
                return "–";
            }
        }

        var text = $"🔊 {Describe(DeviceKind.Output)}\n🎤 {Describe(DeviceKind.Input)}";
        // NotifyIcon.Text is limited to 127 characters.
        if (text.Length > 127)
            text = text.Substring(0, 126) + "…";
        // Setting Text always re-sends the icon to the shell; skip it when nothing changed.
        if (text != _tooltip)
            _tray.Text = _tooltip = text;
    }

    protected override void ExitThreadCore()
    {
        _tray.Visible = false;
        _tray.Dispose();
        _hotkeys.Dispose();
        _refreshTimer.Dispose();
        _menu.Dispose();
        _boldFont?.Dispose();
        _uiThread.Dispose();
        base.ExitThreadCore();
    }
}
