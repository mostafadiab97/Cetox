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
                key.GetValue("UBR") is int ubr ? ubr : null);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return new WindowsFacts(null, null, null, null);
        }
    }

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
