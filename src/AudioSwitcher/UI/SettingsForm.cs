using AudioSwitcher.CoreAudio;

namespace AudioSwitcher.UI;

/// <summary>Hotkeys, per-device options and general options.</summary>
public sealed class SettingsForm : Form
{
    private readonly Settings _settings;
    private readonly List<AudioDevice> _devices;

    private readonly HotkeyBox _cycleOutput = new() { Width = 180 };
    private readonly HotkeyBox _cycleInput = new() { Width = 180 };
    private readonly HotkeyBox _deviceHotkey = new() { Width = 180, Enabled = false };
    private readonly Button _clearDeviceHotkey = new() { Text = Strings.Clear, AutoSize = true, Enabled = false };
    private readonly DataGridView _grid = new();
    private readonly CheckBox _alsoComms = new() { Text = Strings.AlsoComms, AutoSize = true };
    private readonly CheckBox _notifications = new() { Text = Strings.ShowNotifications, AutoSize = true };
    private readonly CheckBox _doubleClick = new() { Text = Strings.DoubleClick, AutoSize = true };
    private readonly CheckBox _autostart = new() { Text = Strings.StartWithWindows, AutoSize = true };

    /// <summary>The edited settings; valid after the dialog returns OK.</summary>
    public Settings Result => _settings;
    public bool AutostartChecked => _autostart.Checked;

    public SettingsForm(Settings current, IEnumerable<AudioDevice> devices)
    {
        _settings = current.Clone();
        _devices = devices.ToList();

        Text = Strings.SettingsTitle;
        Icon = TrayApp.LoadAppIcon(32);
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = SystemFonts.MessageBoxFont ?? Font;
        ClientSize = new Size(720, 600);
        MinimumSize = new Size(600, 500);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        root.Controls.Add(BuildHotkeyGroup());
        root.Controls.Add(BuildDeviceGroup());
        root.Controls.Add(BuildOptionsGroup());
        root.Controls.Add(BuildButtons());

        _cycleOutput.Hotkey = Hotkey.Parse(_settings.CycleOutputHotkey);
        _cycleInput.Hotkey = Hotkey.Parse(_settings.CycleInputHotkey);
        _alsoComms.Checked = _settings.AlsoSetCommunicationsDevice;
        _notifications.Checked = _settings.ShowNotifications;
        _doubleClick.Checked = _settings.DoubleClickCyclesOutput;
        _autostart.Checked = Autostart.IsEnabled;

        FillGrid();
    }

    private GroupBox BuildHotkeyGroup()
    {
        var group = new GroupBox { Text = Strings.GlobalHotkeys, Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(10) };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        table.Controls.Add(new Label { Text = Strings.CycleOutput, AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        table.Controls.Add(_cycleOutput, 1, 0);
        table.Controls.Add(new Label { Text = Strings.CycleInput, AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        table.Controls.Add(_cycleInput, 1, 1);
        group.Controls.Add(table);
        return group;
    }

    private GroupBox BuildDeviceGroup()
    {
        var group = new GroupBox { Text = Strings.Devices, Dock = DockStyle.Fill, Padding = new Padding(10) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label { Text = Strings.DeviceHint, AutoSize = true, MaximumSize = new Size(660, 0), Padding = new Padding(0, 0, 0, 6) });

        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.BorderStyle = BorderStyle.FixedSingle;
        _grid.EditMode = DataGridViewEditMode.EditOnEnter;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Type", HeaderText = Strings.ColType, ReadOnly = true, FillWeight = 18 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = Strings.ColName, ReadOnly = true, FillWeight = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Custom", HeaderText = Strings.ColCustomName, FillWeight = 35 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "InCycle", HeaderText = Strings.ColInCycle, FillWeight = 17 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Hotkey", HeaderText = Strings.ColHotkey, ReadOnly = true, FillWeight = 25 });
        _grid.SelectionChanged += (_, _) => OnDeviceSelected();
        _grid.CellValueChanged += OnCellValueChanged;
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.CurrentCell is DataGridViewCheckBoxCell)
                _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        layout.Controls.Add(_grid);

        var row = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0), WrapContents = false };
        row.Controls.Add(new Label { Text = Strings.HotkeyForSelected, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 0) });
        row.Controls.Add(_deviceHotkey);
        row.Controls.Add(_clearDeviceHotkey);
        _deviceHotkey.HotkeyChanged += (_, _) => SetSelectedDeviceHotkey(_deviceHotkey.Hotkey);
        _clearDeviceHotkey.Click += (_, _) =>
        {
            _deviceHotkey.Hotkey = default;
            SetSelectedDeviceHotkey(default);
        };
        layout.Controls.Add(row);

        group.Controls.Add(layout);
        return group;
    }

    private GroupBox BuildOptionsGroup()
    {
        var group = new GroupBox { Text = Strings.Options, Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(10) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        flow.Controls.AddRange(new Control[] { _alsoComms, _notifications, _doubleClick, _autostart });
        group.Controls.Add(flow);
        return group;
    }

    private Control BuildButtons()
    {
        var ok = new Button { Text = Strings.Ok, AutoSize = true, MinimumSize = new Size(90, 0) };
        var cancel = new Button { Text = Strings.Cancel, AutoSize = true, MinimumSize = new Size(90, 0), DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => OnOk();
        AcceptButton = ok;
        CancelButton = cancel;
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        flow.Controls.Add(cancel);
        flow.Controls.Add(ok);
        return flow;
    }

    private void FillGrid()
    {
        foreach (var d in _devices)
        {
            var index = _grid.Rows.Add(
                d.Kind == DeviceKind.Output ? Strings.Output : Strings.Input,
                d.Name,
                _settings.CustomNames.GetValueOrDefault(d.Id, ""),
                !_settings.ExcludedFromCycle.Contains(d.Id),
                _settings.DeviceHotkeys.GetValueOrDefault(d.Id, ""));
            _grid.Rows[index].Tag = d;
        }
        _grid.ClearSelection();
    }

    private AudioDevice? SelectedDevice => _grid.SelectedRows.Count == 1 ? _grid.SelectedRows[0].Tag as AudioDevice : null;

    private void OnDeviceSelected()
    {
        var device = SelectedDevice;
        _deviceHotkey.Enabled = _clearDeviceHotkey.Enabled = device is not null;
        _deviceHotkey.Hotkey = device is not null ? Hotkey.Parse(_settings.DeviceHotkeys.GetValueOrDefault(device.Id)) : default;
    }

    private void SetSelectedDeviceHotkey(Hotkey hotkey)
    {
        var device = SelectedDevice;
        if (device is null)
            return;
        if (hotkey.IsEmpty)
            _settings.DeviceHotkeys.Remove(device.Id);
        else
            _settings.DeviceHotkeys[device.Id] = hotkey.ToString();
        _grid.SelectedRows[0].Cells["Hotkey"].Value = hotkey.ToString();
    }

    private void OnCellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].Tag is not AudioDevice device)
            return;
        var cell = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
        switch (_grid.Columns[e.ColumnIndex].Name)
        {
            case "InCycle":
                if (cell.Value is true)
                    _settings.ExcludedFromCycle.Remove(device.Id);
                else
                    _settings.ExcludedFromCycle.Add(device.Id);
                break;
            case "Custom":
                var text = (cell.Value as string)?.Trim();
                if (string.IsNullOrEmpty(text))
                    _settings.CustomNames.Remove(device.Id);
                else
                    _settings.CustomNames[device.Id] = text!;
                break;
        }
    }

    private void OnOk()
    {
        _grid.EndEdit();

        var all = new List<Hotkey> { _cycleOutput.Hotkey, _cycleInput.Hotkey };
        all.AddRange(_settings.DeviceHotkeys.Values.Select(Hotkey.Parse));
        var nonEmpty = all.Where(h => !h.IsEmpty).ToList();

        var invalid = nonEmpty.FirstOrDefault(h => !h.IsValid);
        if (!invalid.IsEmpty)
        {
            MessageBox.Show(this, $"{Strings.InvalidHotkey}\n\n{invalid}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var duplicate = nonEmpty.GroupBy(h => h).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            MessageBox.Show(this, $"{Strings.DuplicateHotkey}\n\n{duplicate.Key}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _settings.CycleOutputHotkey = _cycleOutput.Hotkey.ToString();
        _settings.CycleInputHotkey = _cycleInput.Hotkey.ToString();
        _settings.AlsoSetCommunicationsDevice = _alsoComms.Checked;
        _settings.ShowNotifications = _notifications.Checked;
        _settings.DoubleClickCyclesOutput = _doubleClick.Checked;

        DialogResult = DialogResult.OK;
        Close();
    }
}
