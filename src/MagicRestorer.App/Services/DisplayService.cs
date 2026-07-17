using MagicRestorer.Models;
using System.Runtime.InteropServices;

namespace MagicRestorer.Services;

public sealed class DisplayService
{
    public IReadOnlyList<DisplayInfo> GetConnectedDisplays()
    {
        var displays = new List<DisplayInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MonitorInfoEx { Size = Marshal.SizeOf<MonitorInfoEx>() };
            if (!GetMonitorInfo(monitor, ref info)) return true;

            var mode = new DevMode { Size = (short)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(info.DeviceName, -1, ref mode)) return true;

            var friendlyName = GetFriendlyName(info.DeviceName);
            var dpiX = 96u;
            var dpiY = 96u;
            try { _ = GetDpiForMonitor(monitor, 0, out dpiX, out dpiY); } catch { }

            var width = (int)mode.PelsWidth;
            var height = (int)mode.PelsHeight;
            displays.Add(new DisplayInfo
            {
                Id = info.DeviceName,
                DeviceName = info.DeviceName,
                DisplayName = string.IsNullOrWhiteSpace(friendlyName) ? info.DeviceName : friendlyName,
                IsPrimary = (info.Flags & 1) != 0,
                PixelWidth = width,
                PixelHeight = height,
                RefreshRate = mode.DisplayFrequency is 0 or 1 ? 60 : mode.DisplayFrequency,
                ScalePercent = (int)Math.Round(dpiX / 96d * 100),
                IsHdrSupported = null,
                IsHdrEnabled = null,
                WorkAreaX = info.WorkArea.Left,
                WorkAreaY = info.WorkArea.Top,
                WorkAreaWidth = info.WorkArea.Right - info.WorkArea.Left,
                WorkAreaHeight = info.WorkArea.Bottom - info.WorkArea.Top
            });
            return true;
        }, IntPtr.Zero);

        return displays
            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.DeviceName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string? GetFriendlyName(string adapterName)
    {
        var adapter = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
        if (!EnumDisplayDevices(adapterName, 0, ref adapter, 0)) return null;
        return string.IsNullOrWhiteSpace(adapter.DeviceString) ? null : adapter.DeviceString;
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfoEx info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string deviceName, int modeNumber, ref DevMode mode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string? device, uint deviceNumber, ref DisplayDevice displayDevice, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int Size;
        public Rect Monitor;
        public Rect WorkArea;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public short SpecVersion, DriverVersion, Size, DriverExtra;
        public int Fields, PositionX, PositionY, DisplayOrientation, DisplayFixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public short LogPixels;
        public int BitsPerPel;
        public uint PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
        public int ICMMethod, ICMIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }
}
