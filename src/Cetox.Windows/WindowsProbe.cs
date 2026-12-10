using System.IO;
using Cetox.Core;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Reads facts from Windows. Read-only: registry values any standard user may read, and drive sizes.
/// Every read can fail on its own; a failure becomes "unknown" for that item, never a crash (D-015).
/// </summary>
public static class WindowsProbe
{
    private const string CurrentVersionKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    public static WindowsFacts ReadWindows()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(CurrentVersionKey, writable: false);
            if (key is null) return new WindowsFacts(null, null, null, null);
            return new WindowsFacts(
                key.GetValue("ProductName") as string,
                key.GetValue("DisplayVersion") as string,
                key.GetValue("CurrentBuild") as string,
                key.GetValue("UBR") is int ubr ? ubr : null,
                key.GetValue("EditionID") as string);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return new WindowsFacts(null, null, null, null);
        }
    }

    /// <summary>Physical memory: total and still available (GlobalMemoryStatusEx; no rights needed).</summary>
    public static (long Total, long Available)? ReadMemory()
    {
        var status = new MemoryStatus { Length = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? ((long)status.TotalPhys, (long)status.AvailPhys) : null;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    /// <summary>True when Windows settings → Personalization → Colors → "Choose your app mode" is Dark.</summary>
    public static bool AppsUseDarkMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
    }

    /// <summary>Windows' "Transparency effects" switch (Settings → Personalization → Colors). No value means on, as in
    /// Windows itself; a value that cannot be read counts as off, so the window stays solid.</summary>
    public static bool TransparencyEffectsOn()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("EnableTransparency") is not int value || value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    /// <summary>Battery saver (energy saver) is on (GetSystemPowerStatus; no rights needed).</summary>
    public static bool BatterySaverOn() => GetSystemPowerStatus(out var status) && status.SystemStatusFlag == 1;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out PowerStatus status);

    public static IReadOnlyList<DriveFacts> ReadDrives()
    {
        var list = new List<DriveFacts>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                list.Add(new DriveFacts(d.Name.TrimEnd('\\'), d.TotalSize, d.AvailableFreeSpace));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                list.Add(new DriveFacts(d.Name.TrimEnd('\\'), null, null, ex.GetType().Name));
            }
        }
        return list;
    }
}
