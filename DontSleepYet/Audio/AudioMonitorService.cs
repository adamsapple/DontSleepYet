using System.Runtime.InteropServices;

namespace DontSleepYet.Audio;

public enum AudioFormFactor
{
    RemoteNetworkDevice, Speakers, LineLevel, Headphones, Microphone, Headset,
    Handset, UnknownDigitalPassthrough, Spdif, DigitalAudioDisplayDevice, UnknownFormFactor
}

public sealed record AudioDeviceInfo(string Id, string Name, bool IsCapture, AudioFormFactor FormFactor = AudioFormFactor.UnknownFormFactor)
{
    public string DisplayName => $"{Name} ({(IsCapture ? "録音" : "再生")})";
    public string IconGlyph => FormFactor switch
    {
        AudioFormFactor.Headphones or AudioFormFactor.Headset => "\uE7F6",
        AudioFormFactor.Speakers => "\uE767",
        AudioFormFactor.Microphone => "\uE720",
        AudioFormFactor.DigitalAudioDisplayDevice => "\uE7F4",
        _ => IsCapture ? "\uE720" : "\uE767"
    };
}

internal sealed class AudioMonitorService : IDisposable
{
    private readonly IMMDeviceEnumerator enumerator;
    private IMMDevice? device;
    private object? endpoint;
    private IAudioEndpointVolume? volume;
    private VolumeCallback? callback;
    public event Action? VolumeChanged;
    public bool IsConnected => volume is not null;

    public AudioMonitorService()
    {
        var type = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true)!;
        enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(type)!;
    }

    public IReadOnlyList<AudioDeviceInfo> ListDevices()
    {
        var result = new List<AudioDeviceInfo>();
        foreach (var flow in new[] { DataFlow.Render, DataFlow.Capture })
        {
            enumerator.EnumAudioEndpoints(flow, 1, out var collection);
            try
            {
                collection.GetCount(out uint count);
                for (uint i = 0; i < count; i++)
                {
                    collection.Item(i, out var item);
                    try
                    {
                        item.GetId(out string id);
                        item.OpenPropertyStore(0, out var store);
                        try
                        {
                            var key = new PropertyKey { FormatId = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), PropertyId = 14 };
                            store.GetValue(ref key, out var value);
                            try
                            {
                                var name = value.Type == 31 ? Marshal.PtrToStringUni(value.Value) : null;
                                var formFactor = ReadFormFactor(store);
                                result.Add(new(id, name ?? id, flow == DataFlow.Capture, formFactor));
                            }
                            finally { PropVariant.PropVariantClear(ref value); }
                        }
                        finally { Release(store); }
                    }
                    finally { Release(item); }
                }
            }
            finally { Release(collection); }
        }
        return result;
    }

    private static AudioFormFactor ReadFormFactor(IPropertyStore store)
    {
        var key = new PropertyKey { FormatId = new Guid("1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E"), PropertyId = 0 };
        try
        {
            store.GetValue(ref key, out var value);
            try
            {
                uint raw = unchecked((uint)value.Value.ToInt64());
                var factor = (AudioFormFactor)unchecked((int)raw);
                return value.Type == 19 && Enum.IsDefined(factor)
                    ? factor : AudioFormFactor.UnknownFormFactor;
            }
            finally { PropVariant.PropVariantClear(ref value); }
        }
        catch (COMException) { return AudioFormFactor.UnknownFormFactor; }
    }

    public void Connect(string id)
    {
        Disconnect();
        try
        {
            enumerator.GetDevice(id, out device);
            device.GetState(out uint state);
            if (state != 1) throw new InvalidOperationException("デバイスが接続されていません。");
            var iid = typeof(IAudioEndpointVolume).GUID;
            device.Activate(ref iid, 23, IntPtr.Zero, out var instance);
            endpoint = instance;
            volume = (IAudioEndpointVolume)instance;
            callback = new VolumeCallback((_, _) => VolumeChanged?.Invoke());
            volume.RegisterControlChangeNotify(callback);
        }
        catch
        {
            Disconnect();
            throw;
        }
    }

    public bool IsActive()
    {
        if (device is null || volume is null) return false;
        try { device.GetState(out uint state); return state == 1; }
        catch (COMException) { return false; }
    }

    public float GetLevel()
    {
        (volume ?? throw new InvalidOperationException()).GetMasterVolumeLevelScalar(out float level);
        return level;
    }

    public void SetLevel(float level) =>
        (volume ?? throw new InvalidOperationException()).SetMasterVolumeLevelScalar(Math.Clamp(level, 0, 1), IntPtr.Zero);

    public void Disconnect()
    {
        if (volume is not null && callback is not null)
        {
            try { volume.UnregisterControlChangeNotify(callback); }
            catch (COMException) { }
        }
        callback = null;
        volume = null;
        Release(endpoint);
        endpoint = null;
        Release(device);
        device = null;
    }

    public void Dispose()
    {
        Disconnect();
        Release(enumerator);
    }

    private static void Release(object? obj)
    {
        if (obj is not null && Marshal.IsComObject(obj)) Marshal.ReleaseComObject(obj);
    }
}
