using System.Runtime.InteropServices;
using System.Text;
using Windows.Networking.Connectivity;

namespace Lockdown_and_Focus.Platform;

/// <summary>Read-only native Windows status snapshots; never changes OS settings or sends keyboard input.</summary>
internal static class WindowsStatus
{
    [StructLayout(LayoutKind.Sequential)]
    private struct SystemTime
    {
        public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds;
        internal static SystemTime From(DateTimeOffset value) => new()
        {
            Year = (ushort)value.Year, Month = (ushort)value.Month, DayOfWeek = (ushort)value.DayOfWeek,
            Day = (ushort)value.Day, Hour = (ushort)value.Hour, Minute = (ushort)value.Minute, Second = (ushort)value.Second,
            Milliseconds = (ushort)value.Millisecond
        };
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetTimeFormatEx(string? locale, uint flags, ref SystemTime time, string? format, StringBuilder result, int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetDateFormatEx(string? locale, uint flags, ref SystemTime time, string? format, StringBuilder result, int size, string? calendar);
    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public uint BatteryLifeTime, BatteryFullLifeTime;
    }
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out PowerStatus status);

    /// <summary>Formats using the Windows user default locale and its custom AM/PM markers.</summary>
    internal static string? ReadLocalTime(DateTimeOffset value, bool seconds)
    {
        try
        {
            var time = SystemTime.From(value);
            var result = new StringBuilder(256);
            return GetTimeFormatEx(null, seconds ? 0u : 2u, ref time, null, result, result.Capacity) > 0 ? result.ToString() : null;
        }
        catch { return null; }
    }

    /// <summary>Uses the user's native short-date pattern, with a managed fallback.</summary>
    internal static string ReadLocalDate(DateTimeOffset value)
    {
        try
        {
            var time = SystemTime.From(value);
            var result = new StringBuilder(256);
            if (GetDateFormatEx(null, 1, ref time, null, result, result.Capacity, null) > 0) return result.ToString();
        }
        catch { }
        return value.ToString("d", System.Globalization.CultureInfo.CurrentCulture);
    }

    internal sealed record Snapshot(string Network, string NetworkDetail, string Audio, string AudioDetail, string Battery, string BatteryDetail);

    /// <summary>Reads independent indicators so failure of one source does not hide the others.</summary>
    internal static Snapshot Read()
    {
        string network = "Net ?", networkDetail = "Network status unavailable.";
        try
        {
            var profile = NetworkInformation.GetInternetConnectionProfile();
            if (profile is null) { network = "Offline"; networkDetail = "No active Internet connection profile."; }
            else
            {
                var level = profile.GetNetworkConnectivityLevel();
                string kind = profile.IsWlanConnectionProfile ? "Wi-Fi" : profile.IsWwanConnectionProfile ? "Mobile" : "Network";
                var bars = profile.GetSignalBars();
                network = kind + (bars.HasValue ? $" {bars.Value}/5" : "") + (level == NetworkConnectivityLevel.InternetAccess ? "" : " !");
                networkDetail = $"{kind}: {level}" + (bars.HasValue ? $"; signal {bars.Value} of 5 bars." : ".");
            }
        }
        catch { }
        string audio = "Audio ?", audioDetail = "Default output volume unavailable.";
        try
        {
            if (TryAudio(out float volume, out bool muted))
            {
                int percent = (int)Math.Round(Math.Clamp(volume, 0f, 1f) * 100);
                audio = muted ? "Muted" : $"Vol {percent}%";
                audioDetail = $"Default multimedia output: {percent}%; {(muted ? "muted" : "not muted")}.";
            }
        }
        catch { }
        string battery = "Power ?", batteryDetail = "Battery status unavailable.";
        try
        {
            if (GetSystemPowerStatus(out var power))
            {
                if (power.BatteryFlag != 255 && (power.BatteryFlag & 128) != 0)
                {
                    battery = "AC"; batteryDetail = "No system battery reported.";
                }
                else
                {
                    bool known = power.BatteryLifePercent <= 100;
                    bool charging = power.BatteryFlag != 255 && (power.BatteryFlag & 8) != 0;
                    battery = known ? $"{power.BatteryLifePercent}%" + (charging ? " charging" : power.ACLineStatus == 1 ? " AC" : "") : "Battery ?";
                    batteryDetail = (known ? $"Battery: {power.BatteryLifePercent}%." : "Battery percentage unavailable.") +
                        (power.ACLineStatus == 1 ? " Plugged in." : power.ACLineStatus == 0 ? " On battery." : " Power source unknown.") +
                        (charging ? " Charging." : "") + (power.SystemStatusFlag == 1 ? " Battery saver reported." : "");
                }
            }
        }
        catch { }
        return new Snapshot(network, networkDetail, audio, audioDetail, battery, batteryDetail);
    }

    // Core Audio interfaces preserve native vtable order.
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumeratorClass { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, uint mask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint context, IntPtr activation, [MarshalAs(UnmanagedType.IUnknown)] out object endpoint);
    }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr callback);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr callback);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float level, IntPtr context);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, IntPtr context);
        [PreserveSig] int GetMasterVolumeLevel(out float level);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float level, IntPtr context);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, IntPtr context);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float level);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool muted, IntPtr context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
    }

    /// <summary>Reads the default multimedia endpoint; COM references are released on the calling worker.</summary>
    private static bool TryAudio(out float volume, out bool muted)
    {
        volume = 0; muted = false;
        object? enumerator = null, endpoint = null;
        IDevice? device = null;
        try
        {
            enumerator = new DeviceEnumeratorClass();
            if (((IDeviceEnumerator)enumerator).GetDefaultAudioEndpoint(0, 1, out device) < 0 || device is null) return false;
            Guid iid = typeof(IEndpointVolume).GUID;
            if (device.Activate(ref iid, 23, IntPtr.Zero, out endpoint) < 0 || endpoint is not IEndpointVolume output) return false;
            return output.GetMasterVolumeLevelScalar(out volume) >= 0 && output.GetMute(out muted) >= 0;
        }
        finally
        {
            foreach (object? value in new object?[] { endpoint, device, enumerator })
                if (value is not null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
        }
    }
}
