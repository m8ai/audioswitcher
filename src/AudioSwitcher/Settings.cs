using System.Text.Json;

namespace AudioSwitcher;

/// <summary>User settings, stored as JSON in %APPDATA%\AudioSwitcher\settings.json.</summary>
public sealed class Settings
{
    public string CycleOutputHotkey { get; set; } = "Ctrl+Alt+F12";
    public string CycleInputHotkey { get; set; } = "Ctrl+Alt+F11";

    /// <summary>Device id → hotkey that switches straight to that device.</summary>
    public Dictionary<string, string> DeviceHotkeys { get; set; } = new();

    /// <summary>Device ids skipped when cycling through devices.</summary>
    public HashSet<string> ExcludedFromCycle { get; set; } = new();

    /// <summary>Device id → custom display name.</summary>
    public Dictionary<string, string> CustomNames { get; set; } = new();

    public bool AlsoSetCommunicationsDevice { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public bool DoubleClickCyclesOutput { get; set; } = true;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioSwitcher");

    public static string FilePath => Path.Combine(Folder, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), JsonOptions) ?? new Settings();
        }
        catch (Exception)
        {
            // A broken settings file must not keep the app from starting.
        }
        return new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(tmp, FilePath, overwrite: true);
    }

    public Settings Clone() =>
        JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(this, JsonOptions), JsonOptions)!;

    public string DisplayName(CoreAudio.AudioDevice device) =>
        CustomNames.TryGetValue(device.Id, out var name) && !string.IsNullOrWhiteSpace(name) ? name : device.Name;
}
