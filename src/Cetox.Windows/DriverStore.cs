using System.Runtime.InteropServices;
using System.Text;
using Cetox.Core.Actions;

namespace Cetox.Windows;

/// <summary>
/// Windows' driver store, read and changed only through documented SetupAPI calls (0.9 plan section 6): the published
/// packages (oem*.inf), their original name, provider, class and version, the packages devices use (present or not),
/// and removal of one package with DiUninstallDriver (administrator only, through the helper).
/// </summary>
public static class DriverStore
{
    private static string InfFolder => Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF");

    public static IReadOnlyList<DriverPackage> Packages()
    {
        var list = new List<DriverPackage>();
        string[] infs;
        try { infs = Directory.GetFiles(InfFolder, "oem*.inf"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return list; }
        foreach (var path in infs)
        {
            var inf = Path.GetFileName(path);
            if (!OldDrivers.IsPublishedName(inf)) continue;
            var store = StoreLocation(inf);
            if (store is null) continue;
            var handle = SetupOpenInfFileW(path, null, InfStyleWin4, out _);
            if (handle == IntPtr.Zero || handle == new IntPtr(-1)) continue;
            try
            {
                var provider = Text(handle, "Provider") ?? "";
                var cls = Text(handle, "Class") ?? Text(handle, "ClassGUID") ?? "";
                var (date, version) = DriverVer(Text(handle, "DriverVer"));
                var folder = Path.GetDirectoryName(store)!;
                long size = 0;
                try { size = new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                list.Add(new DriverPackage(inf, Path.GetFileName(store), provider, cls, date, version, size));
            }
            finally
            {
                SetupCloseInfFile(handle);
            }
        }
        return list;
    }

    /// <summary>The published INF names that any device on this PC uses, present or not. Throws when Windows' device list
    /// cannot be read to its end: "used by no device" must never come from a failed reading (second review).</summary>
    public static IReadOnlyCollection<string> InUse()
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var set = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, DigcfAllClasses);
        if (set == new IntPtr(-1)) throw NotRead(Marshal.GetLastWin32Error());
        try
        {
            var data = new DevInfoData { Size = Marshal.SizeOf<DevInfoData>() };
            var key = DriverInfPathKey;
            var buffer = new byte[1024];
            for (uint i = 0; ; i++)
            {
                if (!SetupDiEnumDeviceInfo(set, i, ref data))
                {
                    if (Marshal.GetLastWin32Error() is var end and not ErrorNoMoreItems) throw NotRead(end);
                    break;
                }
                if (SetupDiGetDevicePropertyW(set, ref data, ref key, out _, buffer, buffer.Length, out var size, 0))
                {
                    if (size > 2) used.Add(Encoding.Unicode.GetString(buffer, 0, size - 2).TrimEnd('\0'));
                }
                else if (Marshal.GetLastWin32Error() is var why and not ErrorNotFound and not ErrorNoSuchDevInst) throw NotRead(why);
            }
            if (used.Count == 0) throw NotRead(0); // every PC has devices with drivers
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
        return used;
    }

    private const int ErrorNoMoreItems = 259;
    private const int ErrorNotFound = 1168; // a device without a driver has no such property
    private const int ErrorNoSuchDevInst = unchecked((int)0xE000020B); // unplugged while the list was read

    private static IOException NotRead(int code) => new($"Windows' list of devices could not be read (code {code}), so no driver is called unused.");

    /// <summary>Old drivers on this PC now (see <see cref="OldDrivers.Candidates"/>).</summary>
    public static IReadOnlyList<DriverPackage> Old() => OldDrivers.Candidates(Packages(), InUse());

    /// <summary>Removes one package with Windows' own call. Null when done; otherwise Windows' reason.</summary>
    public static string? Remove(string inf, out bool needsRestart)
    {
        needsRestart = false;
        if (!OldDrivers.IsPublishedName(inf)) return "not a driver package name";
        if (DiUninstallDriverW(IntPtr.Zero, Path.Join(InfFolder, inf), 0, out needsRestart)) return null;
        return new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
    }

    private static string? StoreLocation(string inf)
    {
        var buffer = new StringBuilder(1024);
        return SetupGetInfDriverStoreLocationW(inf, IntPtr.Zero, null, buffer, buffer.Capacity, out _) ? buffer.ToString() : null;
    }

    private static string? Text(IntPtr inf, string key)
    {
        var buffer = new StringBuilder(512);
        return SetupGetLineTextW(IntPtr.Zero, inf, "Version", key, buffer, buffer.Capacity, out _) ? buffer.ToString().Trim() : null;
    }

    /// <summary>"DriverVer = 05/17/2024,31.0.15.5244" → its date and version (unknown parts are the smallest).</summary>
    public static (DateTime, Version) DriverVer(string? text)
    {
        var parts = (text ?? "").Split(',', StringSplitOptions.TrimEntries);
        var date = DateTime.TryParseExact(parts[0], ["MM/dd/yyyy", "M/d/yyyy"], System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : DateTime.MinValue;
        var version = parts.Length > 1 && Version.TryParse(parts[1], out var v) ? v : new Version(0, 0);
        return (date, version);
    }

    private const uint InfStyleWin4 = 2, DigcfAllClasses = 0x4;

    [StructLayout(LayoutKind.Sequential)]
    private struct DevInfoData
    {
        public int Size;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DevPropKey
    {
        public Guid Category;
        public uint Id;
    }

    /// <summary>DEVPKEY_Device_DriverInfPath (devpkey.h).</summary>
    private static readonly DevPropKey DriverInfPathKey = new() { Category = new Guid("a8b865dd-2e3d-4094-ad97-e593a70c75d6"), Id = 5 };

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupOpenInfFileW(string fileName, string? infClass, uint infStyle, out uint errorLine);

    [DllImport("setupapi.dll")]
    private static extern void SetupCloseInfFile(IntPtr inf);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupGetLineTextW(IntPtr context, IntPtr inf, string section, string key, StringBuilder buffer, int size, out int required);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupGetInfDriverStoreLocationW(string fileName, IntPtr platform, string? locale, StringBuilder buffer, int size, out int required);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevsW(IntPtr classGuid, string? enumerator, IntPtr parent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInfo(IntPtr set, uint index, ref DevInfoData data);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDevicePropertyW(IntPtr set, ref DevInfoData data, ref DevPropKey key, out uint type, byte[] buffer, int size, out int required, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

    [DllImport("newdev.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DiUninstallDriverW(IntPtr hwnd, string infPath, uint flags, [MarshalAs(UnmanagedType.Bool)] out bool needReboot);
}
