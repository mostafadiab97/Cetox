using Cetox.Core.Diagnostics;

namespace Cetox.Windows;

/// <summary>
/// Room kept for Cetox's own lines on a full Windows drive (review D-05, R-02). The action log line and the holding list
/// are written before anything is touched, and both live on the Windows drive: on the day it is completely full, Cetox
/// could not clean at all. So a small file is kept beside the log while there is room, and given up when one of those
/// writes fails for lack of space; the write is then tried once more, and the result says that the reserve was used.
/// It is made again when the drive has room (at start and after a batch).
/// </summary>
public static class LogReserve
{
    public const long Size = 8L << 20;

    /// <summary>Made only while the drive keeps this much free besides it.</summary>
    public const long MakeOnlyAbove = 1L << 30;

    private static readonly object Gate = new();

    public static string DefaultPath =>
        Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "log-reserve.bin");

    /// <summary>Set when the reserve was given up; read (and cleared) by whoever tells the user.</summary>
    public static bool Used { get; private set; }

    public static bool TakeUsed()
    {
        lock (Gate)
        {
            var used = Used;
            Used = false;
            return used;
        }
    }

    /// <summary>Makes the reserve when it is missing and the drive has room. Never throws.</summary>
    public static void Make(string? path = null)
    {
        path ??= DefaultPath;
        lock (Gate)
        {
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length == Size) return;
                var folder = Path.GetDirectoryName(path)!;
                Directory.CreateDirectory(folder);
                if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))!).AvailableFreeSpace < MakeOnlyAbove) return;
                using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                stream.SetLength(Size);
                stream.Position = Size - 1;
                stream.WriteByte(0); // the space is really taken, not only promised
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Diag.Problem("reserve", "could not be made", ex);
            }
        }
    }

    /// <summary>Gives the reserve up so a line that did not fit can be written. False when there was none.</summary>
    public static bool Release(string? path = null)
    {
        path ??= DefaultPath;
        lock (Gate)
        {
            try
            {
                if (!File.Exists(path)) return false;
                File.Delete(path);
                Used = true;
                Diag.Info("reserve", "given up: the Windows drive was full");
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }

    /// <summary>Whether the drive of <paramref name="path"/> has (almost) no room left: less than the reserve.</summary>
    public static bool Full(string path)
    {
        try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path))!).AvailableFreeSpace < Size; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    /// <summary>Whether an error says the disk is full (ERROR_DISK_FULL, ERROR_HANDLE_DISK_FULL).</summary>
    public static bool IsDiskFull(Exception ex) => (ex.HResult & 0xFFFF) is 0x70 or 0x27;

    /// <summary>One write that may meet a full disk: tried, then once more after the reserve is given up.</summary>
    public static bool Write(Func<bool> write, Func<Exception?> lastError, string? path = null)
    {
        if (write()) return true;
        return lastError() is { } ex && IsDiskFull(ex) && Release(path) && write();
    }
}
