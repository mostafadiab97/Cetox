using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Cetox.Core.Actions;
using Microsoft.Win32.SafeHandles;

namespace Cetox.Windows;

/// <summary>
/// The file operations of a cleaning batch (0.5 plan, sections 3 and 8), with documented Windows APIs only (L-01):
/// <list type="bullet">
/// <item>Every file is opened <b>exclusively</b> (no sharing) and <b>without following links</b>. A file another program
/// has open fails to open: it is "in use" and left alone, never forced (L-03).</item>
/// <item>Size, times, link count and attributes are read <b>through that open handle</b>, and the delete is done
/// <b>through the same handle</b> (SetFileInformationByHandle, FileDispositionInfo): the file deleted is exactly the
/// file checked, even if something renamed or replaced a file of that name in the meantime.</item>
/// <item>Holding area: copy to "name.cetox-partial" while hashing, flush, read the copy back and compare length and
/// SHA-256, give it the original's times, rename it, then delete the original through its handle. Any failure before
/// that delete removes the partial copy and leaves the original untouched. A full drive is reported as such (L-04).</item>
/// <item>Files with more than one name (hard links) are left alone: removing one name frees nothing.</item>
/// </list>
/// </summary>
public sealed class FileActions(IRecycleBin recycleBin) : IFileActions
{
    public const string HoldingFolderName = "Cetox Holding";
    private const string Partial = ".cetox-partial";

    public bool Unchanged(PlannedFile file)
    {
        try
        {
            var info = new FileInfo(file.Path);
            if (!info.Exists || (info.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            if (info.Length != file.Size || Changed(info.LastWriteTimeUtc, info.CreationTimeUtc) != file.ChangedUtc) return false;
            // No link or junction anywhere between the place folder and the file: the path must lead where it led at review.
            for (var dir = info.Directory; dir is not null; dir = dir.Parent)
            {
                if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                if (string.Equals(dir.FullName.TrimEnd('\\'), file.Root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false; // never reached the place folder: not inside it
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    /// <summary>Same definition as the Look (CleanupMeasurer): the later of written and created.</summary>
    public static DateTime Changed(DateTime writeUtc, DateTime createdUtc) => writeUtc > createdUtc ? writeUtc : createdUtc;

    public ActResult Delete(PlannedFile file)
    {
        using var opened = Open(file.Path, file.Size, file.ChangedUtc, read: false, out var fail, out _);
        if (opened is null) return fail;
        return MarkDeleted(opened) is { } error ? new ActResult(ActKind.Failed, error) : new ActResult(ActKind.Done);
    }

    /// <summary>Deletes a file opened with <see cref="Open"/> through its handle.</summary>
    public static ActResult DeleteOpened(SafeFileHandle opened) =>
        MarkDeleted(opened) is { } error ? new ActResult(ActKind.Failed, error) : new ActResult(ActKind.Done);

    public ActResult Recycle(PlannedFile file)
    {
        // Checked like the others first (exclusive open = not in use, same file), then handed to the shell by path.
        using (var opened = Open(file.Path, file.Size, file.ChangedUtc, read: false, out var fail, out _))
        {
            if (opened is null) return fail;
        }
        return recycleBin.Recycle(file.Path);
    }

    public ActResult Hold(PlannedFile file, string batchId, string drive)
    {
        using var source = Open(file.Path, file.Size, file.ChangedUtc, read: true, out var fail, out var facts);
        if (source is null) return fail;
        return MoveChecked(source, facts, HeldPath(drive, batchId, file.Path), drive);
    }

    /// <summary>
    /// The one way Cetox moves a file between drives (holding and restoring): copy to "target.cetox-partial" while
    /// hashing, flush, read the copy back and compare length and SHA-256, give it the source's times, rename it to
    /// <paramref name="target"/> (never over an existing file), then delete the source through its open handle. Any
    /// failure before that delete removes the partial copy and leaves the source untouched.
    /// </summary>
    public static ActResult MoveChecked(SafeFileHandle source, OpenFacts facts, string target, string targetDrive)
    {
        var partial = target + Partial;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            byte[] hash;
            // The source is read through its handle with RandomAccess, never wrapped in a FileStream: closing a stream
            // closes its handle, and the original must be deleted through this very handle afterwards (0.5 CI run).
            // Buffered writes and one flush to the disk before the rename (write-through on every block made restoring
            // 20,000 files to the runner's C: eight times slower than holding them, 0.5 speed test).
            using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16))
            using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var buffer = new byte[1 << 16];
                long offset = 0;
                int read;
                while ((read = RandomAccess.Read(source, buffer, offset)) > 0)
                {
                    sha.AppendData(buffer, 0, read);
                    output.Write(buffer, 0, read);
                    offset += read;
                }
                output.Flush(flushToDisk: true);
                hash = sha.GetHashAndReset();
                if (output.Length != facts.Size) throw new IOException("the copy has a different length");
            }
            if (!HashOf(partial).AsSpan().SequenceEqual(hash)) throw new IOException("the copy differs from the original");
            File.SetCreationTimeUtc(partial, facts.CreatedUtc);
            File.SetLastWriteTimeUtc(partial, facts.WrittenUtc);
            File.Move(partial, target); // never overwrites: a name already there is an error, not a loss
            if (MarkDeleted(source) is { } error)
            {
                TryDelete(target); // the source stays; the copy goes, so nothing is kept twice
                return new ActResult(ActKind.Failed, error);
            }
            return new ActResult(ActKind.Done, HeldAt: target);
        }
        catch (IOException ex) when (IsDiskFull(ex))
        {
            TryDelete(partial);
            return new ActResult(ActKind.DiskFull, $"{targetDrive} is full");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(partial);
            return new ActResult(ActKind.Failed, ex.Message);
        }
    }

    /// <summary>"D:\Cetox Holding\&lt;batch&gt;\files\C\Users\…": a mirror of the original path, one folder per batch.</summary>
    public static string HeldPath(string drive, string batchId, string original) =>
        Path.Join(drive.TrimEnd('\\') + "\\", HoldingFolderName, batchId, "files", original[..1], original[3..]);

    private static byte[] HashOf(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, 1 << 16, FileOptions.SequentialScan);
        return SHA256.HashData(stream);
    }

    /// <summary>Size and times of an open file, read through its handle.</summary>
    public readonly record struct OpenFacts(long Size, DateTime CreatedUtc, DateTime WrittenUtc);

    /// <summary>Opens a file exclusively without following links and checks it is still the expected file (size and,
    /// when given, changed time). Null with the reason when it cannot be used.</summary>
    public static SafeFileHandle? Open(string path, long size, DateTime? changedUtc, bool read, out ActResult fail, out OpenFacts facts)
    {
        fail = default;
        facts = default;
        var access = DeleteAccess | ReadAttributes | (read ? GenericRead : 0);
        var handle = CreateFileW(path, access, 0, IntPtr.Zero, OpenExisting, OpenReparsePoint | (read ? SequentialScan : 0), IntPtr.Zero);
        if (handle.IsInvalid)
        {
            var code = Marshal.GetLastWin32Error();
            handle.Dispose();
            fail = code switch
            {
                ErrorSharingViolation or ErrorLockViolation => new ActResult(ActKind.InUse),
                ErrorFileNotFound or ErrorPathNotFound => new ActResult(ActKind.Gone),
                _ => new ActResult(ActKind.Failed, new Win32Exception(code).Message),
            };
            return null;
        }
        if (!GetFileInformationByHandle(handle, out var info))
        {
            fail = new ActResult(ActKind.Failed, new Win32Exception(Marshal.GetLastWin32Error()).Message);
            handle.Dispose();
            return null;
        }
        var length = ((long)info.FileSizeHigh << 32) | info.FileSizeLow;
        facts = new OpenFacts(length, FromFileTime(info.CreationTime), FromFileTime(info.LastWriteTime));
        var changed = Changed(facts.WrittenUtc, facts.CreatedUtc);
        if ((info.FileAttributes & (uint)FileAttributes.ReparsePoint) != 0 || (info.FileAttributes & (uint)FileAttributes.Directory) != 0
            || length != size || (changedUtc is { } expected && changed != expected))
        {
            fail = new ActResult(ActKind.Gone, "changed since the review");
            handle.Dispose();
            return null;
        }
        if (info.NumberOfLinks > 1)
        {
            fail = new ActResult(ActKind.Failed, "it has other names on the disk (hard links), so removing it would free nothing");
            handle.Dispose();
            return null;
        }
        return handle;
    }

    /// <summary>Marks the open file for deletion; Windows removes it when the handle closes. Null on success.</summary>
    private static string? MarkDeleted(SafeFileHandle handle)
    {
        var info = new FileDispositionInfo { DeleteFile = true };
        return SetFileInformationByHandle(handle, FileDispositionInfoClass, ref info, Marshal.SizeOf<FileDispositionInfo>())
            ? null : new Win32Exception(Marshal.GetLastWin32Error()).Message;
    }

    private static DateTime FromFileTime(System.Runtime.InteropServices.ComTypes.FILETIME t) =>
        DateTime.FromFileTimeUtc(((long)(uint)t.dwHighDateTime << 32) | (uint)t.dwLowDateTime);

    private static bool IsDiskFull(IOException ex) => (ex.HResult & 0xFFFF) is ErrorDiskFull or ErrorHandleDiskFull;

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private const uint GenericRead = 0x80000000, DeleteAccess = 0x00010000, ReadAttributes = 0x0080;
    private const uint OpenExisting = 3, OpenReparsePoint = 0x00200000, SequentialScan = 0x08000000;
    private const int FileDispositionInfoClass = 4;
    private const int ErrorFileNotFound = 2, ErrorPathNotFound = 3, ErrorSharingViolation = 32, ErrorLockViolation = 33;
    private const int ErrorHandleDiskFull = 39, ErrorDiskFull = 112;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileDispositionInfo
    {
        [MarshalAs(UnmanagedType.U1)]
        public bool DeleteFile;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ByHandleFileInformation
    {
        public uint FileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
        public uint VolumeSerialNumber;
        public uint FileSizeHigh;
        public uint FileSizeLow;
        public uint NumberOfLinks;
        public uint FileIndexHigh;
        public uint FileIndexLow;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out ByHandleFileInformation info);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, ref FileDispositionInfo info, int size);
}

/// <summary>Puts one file in Windows' Recycle Bin (implemented with the shell's own delete, Explorer's way).</summary>
public interface IRecycleBin
{
    ActResult Recycle(string path);
}
