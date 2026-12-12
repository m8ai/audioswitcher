using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace AudioSwitcher;

/// <summary>User settings, stored as JSON in %APPDATA%\AudioSwitcher\settings.json.</summary>
[DataContract]
public sealed class Settings
{
    [DataMember] public string CycleOutputHotkey { get; set; } = "";
    [DataMember] public string CycleInputHotkey { get; set; } = "";

    /// <summary>Device id → hotkey that switches straight to that device.</summary>
    [DataMember] public Dictionary<string, string> DeviceHotkeys { get; set; } = new();

    /// <summary>Device ids skipped when cycling through devices.</summary>
    [DataMember] public HashSet<string> ExcludedFromCycle { get; set; } = new();

    /// <summary>Device id → custom display name.</summary>
    [DataMember] public Dictionary<string, string> CustomNames { get; set; } = new();

    [DataMember] public bool AlsoSetCommunicationsDevice { get; set; }
    [DataMember] public bool ShowNotifications { get; set; }
    [DataMember] public bool DoubleClickCyclesOutput { get; set; }

    public Settings() => SetDefaults();

    // The serializer skips constructors, so defaults for missing entries are set here.
    [OnDeserializing]
    private void OnDeserializing(StreamingContext context) => SetDefaults();

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        DeviceHotkeys ??= new();
        ExcludedFromCycle ??= new();
        CustomNames ??= new();
        CycleOutputHotkey ??= "";
        CycleInputHotkey ??= "";
    }

    private void SetDefaults()
    {
        CycleOutputHotkey = "Ctrl+Alt+F12";
        CycleInputHotkey = "Ctrl+Alt+F11";
        DeviceHotkeys = new();
        ExcludedFromCycle = new();
        CustomNames = new();
        AlsoSetCommunicationsDevice = true;
        ShowNotifications = true;
        DoubleClickCyclesOutput = true;
    }

    private static readonly DataContractJsonSerializer Serializer = new(
        typeof(Settings), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioSwitcher");

    public static string FilePath => Path.Combine(Folder, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return FromJson(File.ReadAllBytes(FilePath));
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
        File.WriteAllBytes(tmp, ToJson());
        if (File.Exists(FilePath))
            File.Replace(tmp, FilePath, null);
        else
            File.Move(tmp, FilePath);
    }

    public Settings Clone() => FromJson(ToJson());

    private byte[] ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, ownsStream: false, indent: true))
            Serializer.WriteObject(writer, this);
        return stream.ToArray();
    }

    private static Settings FromJson(byte[] json)
    {
        using var stream = new MemoryStream(json);
        return (Settings?)Serializer.ReadObject(stream) ?? new Settings();
    }

    public string DisplayName(CoreAudio.AudioDevice device) =>
        CustomNames.TryGetValue(device.Id, out var name) && !string.IsNullOrWhiteSpace(name) ? name : device.Name;
}
