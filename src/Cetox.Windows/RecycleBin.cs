using System.Runtime.InteropServices;
using Cetox.Core.Actions;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>Why Windows' Recycle Bin is off.</summary>
public enum BinOff { Rule, Setting }

/// <summary>
/// Windows' Recycle Bin, used the way Explorer uses it: the shell's delete with "allow undo" (SHFileOperation,
/// documented). The Recycle Bin can turn a delete into a permanent one (a file too big for it, a drive without one,
/// the bin switched off). Cetox guards against that twice: <see cref="Fits"/> is checked before a batch (the review
/// sheet does not offer the bin when it would not fit), and every call asks the shell to warn before it would delete
/// permanently (FOF_WANTNUKEWARNING), so it never becomes permanent without the user seeing Windows' own question.
/// </summary>
/// <param name="owner">The Cetox window: if Windows asks anything, its question appears in front of Cetox (review 0.5, 6).</param>
public sealed class ShellRecycleBin(IntPtr owner = default) : IRecycleBin
{
    private const uint FoDelete = 3;
    private const ushort FofSilent = 0x0004, FofNoConfirmation = 0x0010, FofAllowUndo = 0x0040, FofNoErrorUi = 0x0400,
        FofNoConnectedElements = 0x2000, FofWantNukeWarning = 0x4000;

    public ActResult Recycle(string path)
    {
        var op = new ShFileOpStruct
        {
            hwnd = owner,
            wFunc = FoDelete,
            pFrom = path + "\0\0", // the API takes a list ended by two zeros
            // Only the listed file: without FOF_NO_CONNECTED_ELEMENTS Windows takes "page_files" along with "page.htm"
            // (inbox 61), a folder the user never saw listed.
            fFlags = FofAllowUndo | FofNoConfirmation | FofSilent | FofNoErrorUi | FofNoConnectedElements | FofWantNukeWarning,
        };
        var code = SHFileOperationW(ref op);
        return Judge(code, op.fAnyOperationsAborted, File.Exists(path), () => InBin(path));
    }

    /// <summary>The reason when a file is gone and nobody knows where to: never "done", never "was already gone" (NEV-05).</summary>
    public const string Lost = Reasons.BinLost;

    /// <summary>What Windows' answer means. A file that is gone although Windows reported an error or a cancelled step counts as
    /// moved only when it is found in the bin; until 0.14.0 it was called done without looking.</summary>
    public static ActResult Judge(int code, bool aborted, bool stillThere, Func<bool> inBin)
    {
        if (!stillThere) return (code == 0 && !aborted) || inBin() ? new ActResult(ActKind.Done) : new ActResult(ActKind.Failed, Lost);
        if (aborted) return new ActResult(ActKind.Failed, Reasons.BinWouldDelete);
        return code is 0x20 or 0x21 ? new ActResult(ActKind.InUse) : new ActResult(ActKind.Failed, Reasons.With(Reasons.BinCode, $"0x{code:X}"));
    }

    /// <summary>Whether this account's Recycle Bin holds a file that came from <paramref name="path"/>.</summary>
    public static bool InBin(string path)
    {
        using var me = System.Security.Principal.WindowsIdentity.GetCurrent();
        return BinContents.Find(Path.Join(path[..2] + "\\", "$Recycle.Bin", me.User!.Value), path) is not null;
    }

    /// <summary>Share of a drive Windows gives its Recycle Bin when the user has not set a size: Cetox assumes the
    /// smallest usual default, so its estimate errs on the side of "does not fit".</summary>
    public const double AssumedShare = 0.05;

    /// <summary>
    /// Whether a batch fits the Recycle Bin of the drive it is on without Windows throwing anything away: the bin is
    /// switched on, the batch fits next to what is already in it, and no single file is larger than the bin. The bin's
    /// size and on/off setting are read where the Recycle Bin settings store them; when they cannot be read, the
    /// cautious default share above is assumed.
    /// </summary>
    public static bool Fits(string drive, long batchBytes, long largestFile) => Room(drive) is { } room && room.Fits(batchBytes, largestFile);

    /// <summary>The Recycle Bin of a drive, read once for a review (D-01: judged again at every tick without reading
    /// Windows again). Null when it is switched off (setting or policy) or cannot be read: then nothing fits.</summary>
    public static BinRoom? Room(string drive)
    {
        var root = drive.TrimEnd('\\') + "\\";
        try
        {
            var total = new DriveInfo(root).TotalSize;
            var (capacity, off) = Setting(root, total);
            if (off || capacity <= 0 || SwitchedOffByPolicy()) return null;
            var info = new ShQueryRbInfo { cbSize = Marshal.SizeOf<ShQueryRbInfo>() };
            var used = SHQueryRecycleBinW(root, ref info) == 0 ? info.i64Size : capacity; // unknown use: assume full
            return new BinRoom(capacity, used);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Why a drive's Recycle Bin is off: a rule of the organization, its own settings, or null when it is on (WAY-07).</summary>
    public static BinOff? Off(string drive)
    {
        var root = drive.TrimEnd('\\') + "\\";
        try { return SwitchedOffByPolicy() ? BinOff.Rule : Setting(root, 0).Off ? BinOff.Setting : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }

    /// <summary>The number of items in a drive's Recycle Bin, or null when Windows does not say. Compared before and
    /// after a batch: if the bin gained fewer files than Cetox handed it, the user is told that Windows may have
    /// deleted some permanently.</summary>
    public static long? Items(string drive)
    {
        var info = new ShQueryRbInfo { cbSize = Marshal.SizeOf<ShQueryRbInfo>() };
        return SHQueryRecycleBinW(drive.TrimEnd('\\') + "\\", ref info) == 0 ? info.i64NumItems : null;
    }

    /// <summary>The group policy "Do not move deleted files to the Recycle Bin" (for the user or the whole PC).</summary>
    private static bool SwitchedOffByPolicy()
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var k = hive.OpenSubKey(key);
            if (k?.GetValue("NoRecycleFiles") is int v && v != 0) return true;
        }
        return false;
    }

    private static (long Capacity, bool Off) Setting(string root, long total)
    {
        var fallback = ((long)(total * AssumedShare), false);
        var name = new char[64];
        if (!GetVolumeNameForVolumeMountPointW(root, name, name.Length)) return fallback;
        var volume = new string(name).TrimEnd('\0'); // \\?\Volume{guid}\
        var start = volume.IndexOf('{');
        var end = volume.IndexOf('}');
        if (start < 0 || end < start) return fallback;
        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\{volume[start..(end + 1)]}");
        if (key is null) return fallback;
        var off = key.GetValue("NukeOnDelete") is int n && n != 0;
        var capacity = key.GetValue("MaxCapacity") is int mb && mb > 0 ? (long)mb << 20 : fallback.Item1;
        return (capacity, off);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileOpStruct
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ShQueryRbInfo
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperationW(ref ShFileOpStruct op);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBinW(string root, ref ShQueryRbInfo info);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeNameForVolumeMountPointW(string mountPoint, [Out] char[] volumeName, int length);
}
