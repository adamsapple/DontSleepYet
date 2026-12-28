using System.Runtime.InteropServices;
using System.Linq;

namespace AudioMonitorTest;

internal static class Program
{
    private sealed record DeviceInfo(string Id, string Name, DataFlow Flow);

    private static int Main()
    {
        IMMDeviceEnumerator? enumerator = null;
        IMMDevice? device = null;
        object? endpoint = null;
        IAudioEndpointVolume? volume = null;
        var callback = new VolumeCallback();
        var registered = false;
        try
        {
            var type = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true)!;
            enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(type)!;
            var devices = new List<DeviceInfo>();
            foreach (var flow in new[] { DataFlow.Render, DataFlow.Capture })
            {
                Console.WriteLine(flow == DataFlow.Render ? "再生デバイス" : "録音デバイス");
                enumerator.EnumAudioEndpoints(flow, 1, out var collection);
                try
                {
                    collection.GetCount(out uint count);
                    for (uint i = 0; i < count; i++)
                    {
                        collection.Item(i, out var item);
                        try
                        {
                            item.GetId(out var id);
                            var name = GetName(item, id);
                            devices.Add(new DeviceInfo(id, name, flow));
                            Console.WriteLine($"  [{devices.Count}] {name}");
                        }
                        finally { Release(item); }
                    }
                    if (count == 0) Console.WriteLine("  (なし)");
                }
                finally { Release(collection); }
            }

            if (devices.Count == 0) return 0;
            int selection;
            while (true)
            {
                Console.Write("番号を入力してください (q で終了) > ");
                string? input = Console.ReadLine();
                if (input is null || input.Equals("q", StringComparison.OrdinalIgnoreCase)) return 0;
                if (int.TryParse(input, out selection) && selection >= 1 && selection <= devices.Count) break;
                Console.WriteLine("有効な番号を入力してください。");
            }

            var selected = devices[selection - 1];
            enumerator.GetDevice(selected.Id, out device);
            var iid = typeof(IAudioEndpointVolume).GUID;
            device.Activate(ref iid, 23, IntPtr.Zero, out endpoint);
            volume = (IAudioEndpointVolume)endpoint;
            volume.RegisterControlChangeNotify(callback);
            registered = true;
            volume.GetMasterVolumeLevelScalar(out float level);
            volume.GetMute(out bool muted);
            Console.WriteLine($"監視対象: {selected.Name}");
            PrintLevel("現在", level, muted);
            Console.WriteLine("音量・ミュートの変更を監視中。Enter で終了します。");
            Console.ReadLine();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"エラー: {ex.Message}");
            return 1;
        }
        finally
        {
            if (registered && volume is not null)
            {
                try { volume.UnregisterControlChangeNotify(callback); }
                catch (COMException ex) { Console.Error.WriteLine(ex.Message); }
            }
            Release(endpoint);
            Release(device);
            Release(enumerator);
            GC.KeepAlive(callback);
        }
    }

    private static string GetName(IMMDevice device, string fallback)
    {
        device.OpenPropertyStore(0, out var store);
        try
        {
            var key = new PropertyKey
            {
                FormatId = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
                PropertyId = 14
            };
            store.GetValue(ref key, out var value);
            try { return value.Type == 31 ? Marshal.PtrToStringUni(value.Value) ?? fallback : fallback; }
            finally { PropVariant.PropVariantClear(ref value); }
        }
        finally { Release(store); }
    }

    internal static void PrintLevel(string label, float level, bool muted) =>
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {label} 音量: {level:P0}  ミュート: {(muted ? "ON" : "OFF")}");

    private static void Release(object? instance)
    {
        if (instance is not null && Marshal.IsComObject(instance)) Marshal.ReleaseComObject(instance);
    }
}
