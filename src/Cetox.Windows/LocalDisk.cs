using System.Runtime.InteropServices;

namespace Cetox.Windows;

/// <summary>
/// Review R-05: whether a folder is on a disk of this PC. A network share, a mapped network drive and a substituted
/// drive (subst) are not: reading them is slow and loads the server, and Cetox refuses to remove a file whose real
/// place is not the listed one, so the user's folders there are not looked at (said in one line).
/// </summary>
public static class LocalDisk
{
    public static bool Holds(string folder)
    {
        if (folder.StartsWith(@"\\", StringComparison.Ordinal)) return false;
        var root = Path.GetPathRoot(folder);
        if (root is not { Length: >= 2 } || root[1] != ':') return false;
        try
        {
            if (new DriveInfo(root).DriveType is DriveType.Network or DriveType.NoRootDirectory) return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
        return !Substituted(root[..2]);
    }

    /// <summary>A drive made by subst (or DefineDosDevice) points to "\??\C:\folder"; a real volume to "\Device\…".</summary>
    public static bool Substituted(string drive)
    {
        var buffer = new char[1024];
        var n = QueryDosDeviceW(drive, buffer, buffer.Length);
        if (n == 0) return false; // not known: treated as a local disk, as before
        var end = Array.IndexOf(buffer, '\0');
        var target = new string(buffer, 0, end < 0 ? (int)n : end);
        return target.StartsWith(@"\??\", StringComparison.Ordinal);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint QueryDosDeviceW(string deviceName, char[] targetPath, int max);
}
