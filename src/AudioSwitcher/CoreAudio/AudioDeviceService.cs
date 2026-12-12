using System.Runtime.InteropServices;

namespace AudioSwitcher.CoreAudio;

public enum DeviceKind
{
    Output,
    Input,
}

public sealed record AudioDevice(string Id, string Name, DeviceKind Kind, bool IsDefault);

public static class DeviceCycle
{
    /// <summary>
    /// The device after the current default, in list order, skipping excluded devices.
    /// Null if there is nothing to switch to. The current default may itself be excluded.
    /// </summary>
    public static AudioDevice? Next(IReadOnlyList<AudioDevice> devices, ICollection<string> excluded)
    {
        var start = -1;
        for (var i = 0; i < devices.Count; i++)
        {
            if (devices[i].IsDefault)
            {
                start = i;
                break;
            }
        }
        for (var step = 1; step <= devices.Count; step++)
        {
            var candidate = devices[(start + step) % devices.Count];
            if (!candidate.IsDefault && !excluded.Contains(candidate.Id))
                return candidate;
        }
        return null;
    }
}

/// <summary>
/// Lists audio endpoints, changes the default endpoint and reports changes made
/// anywhere in Windows (plugging in a headset, switching in the sound settings, ...).
/// </summary>
public sealed class AudioDeviceService : IDisposable
{
    private readonly IMMDeviceEnumerator _enumerator;
    private readonly NotificationClient _notifications;
    private readonly IReadOnlyList<AudioDevice>?[] _cache = new IReadOnlyList<AudioDevice>?[2];
    private int _cacheVersion;
    private bool _disposed;

    /// <summary>Raised (on a COM thread) whenever devices or defaults change.</summary>
    public event EventHandler? DevicesChanged;

    public AudioDeviceService()
    {
        _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        _notifications = new NotificationClient(this);
        _enumerator.RegisterEndpointNotificationCallback(_notifications);
    }

    /// <summary>
    /// The active devices of one kind. The list is cached and re-read only after Windows
    /// reports a change, so menus, tooltips and hotkeys don't query the audio stack each time.
    /// </summary>
    public IReadOnlyList<AudioDevice> GetDevices(DeviceKind kind)
    {
        var version = Volatile.Read(ref _cacheVersion);
        var cached = _cache[(int)kind];
        if (cached is not null)
            return cached;

        var devices = ReadDevices(kind);
        // Keep the result only if no change notification arrived while reading.
        // Store first, then re-check: Invalidate() bumps the version before clearing.
        _cache[(int)kind] = devices;
        if (Volatile.Read(ref _cacheVersion) != version)
            _cache[(int)kind] = null;
        return devices;
    }

    /// <summary>Forgets the cached device lists. Safe to call from any thread.</summary>
    public void Invalidate()
    {
        Interlocked.Increment(ref _cacheVersion);
        _cache[0] = null;
        _cache[1] = null;
    }

    private IReadOnlyList<AudioDevice> ReadDevices(DeviceKind kind)
    {
        var flow = ToFlow(kind);
        var defaultId = GetDefaultId(flow, ERole.Multimedia);

        var result = new List<AudioDevice>();
        Check(_enumerator.EnumAudioEndpoints(flow, DeviceState.Active, out var collection));
        try
        {
            Check(collection.GetCount(out var count));
            for (uint i = 0; i < count; i++)
            {
                if (collection.Item(i, out var device) != 0)
                    continue;
                try
                {
                    if (device.GetId(out var id) != 0)
                        continue;
                    result.Add(new AudioDevice(id, ReadName(device), kind, id == defaultId));
                }
                finally
                {
                    Marshal.ReleaseComObject(device);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(collection);
        }

        result.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        return result;
    }

    public AudioDevice? GetDefault(DeviceKind kind) => GetDevices(kind).FirstOrDefault(d => d.IsDefault);

    /// <summary>Makes the device the Windows default. Optionally also the default communications device.</summary>
    public void SetDefault(string deviceId, bool includeCommunications)
    {
        var policy = (IPolicyConfig)new PolicyConfigClientComObject();
        try
        {
            Check(policy.SetDefaultEndpoint(deviceId, ERole.Console));
            Check(policy.SetDefaultEndpoint(deviceId, ERole.Multimedia));
            if (includeCommunications)
                Check(policy.SetDefaultEndpoint(deviceId, ERole.Communications));
        }
        finally
        {
            Marshal.ReleaseComObject(policy);
            // Windows reports the change asynchronously; don't serve the old default meanwhile.
            Invalidate();
        }
    }

    private string? GetDefaultId(EDataFlow flow, ERole role)
    {
        if (_enumerator.GetDefaultAudioEndpoint(flow, role, out var device) != 0 || device is null)
            return null;
        try
        {
            return device.GetId(out var id) == 0 ? id : null;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static string ReadName(IMMDevice device)
    {
        const int STGM_READ = 0;
        if (device.OpenPropertyStore(STGM_READ, out var store) != 0)
            return "Unknown device";
        try
        {
            return ReadString(store, PropertyKey.DeviceFriendlyName) ?? "Unknown device";
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    private static string? ReadString(IPropertyStore store, PropertyKey key)
    {
        if (store.GetValue(ref key, out var value) != 0)
            return null;
        try
        {
            return value.AsString();
        }
        finally
        {
            NativeMethods.PropVariantClear(ref value);
        }
    }

    private static EDataFlow ToFlow(DeviceKind kind) => kind == DeviceKind.Output ? EDataFlow.Render : EDataFlow.Capture;

    private static void Check(int hr)
    {
        if (hr != 0)
            Marshal.ThrowExceptionForHR(hr);
    }

    private void RaiseChanged()
    {
        Invalidate();
        DevicesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            _enumerator.UnregisterEndpointNotificationCallback(_notifications);
        }
        catch (COMException)
        {
        }
        Marshal.ReleaseComObject(_enumerator);
    }

    [ComVisible(true)]
    private sealed class NotificationClient : IMMNotificationClient
    {
        private readonly AudioDeviceService _owner;

        public NotificationClient(AudioDeviceService owner) => _owner = owner;

        public void OnDeviceStateChanged(string deviceId, uint newState) => _owner.RaiseChanged();
        public void OnDeviceAdded(string deviceId) => _owner.RaiseChanged();
        public void OnDeviceRemoved(string deviceId) => _owner.RaiseChanged();
        public void OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? defaultDeviceId) => _owner.RaiseChanged();

        public void OnPropertyValueChanged(string deviceId, PropertyKey key)
        {
            if (key.FormatId == PropertyKey.DeviceFriendlyName.FormatId && key.PropertyId == PropertyKey.DeviceFriendlyName.PropertyId)
                _owner.RaiseChanged();
        }
    }
}
