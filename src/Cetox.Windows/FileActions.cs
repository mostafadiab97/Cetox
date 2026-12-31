using Cetox.Core.Diagnostics;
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
/// <param name="userSid">The Windows account whose holding folder is used (review 0.5, B2); the current one by default.</param>
/// <param name="stop">Stop also works in the middle of a big file (review R-06): its partial copy goes, the original stays.</param>
public sealed class FileActions(IRecycleBin recycleBin, string? userSid = null, CancellationToken stop = default) : IFileActions
{
    private readonly string _sid = userSid ?? HoldingStore.CurrentSid();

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

    public bool Gone(PlannedFile file) => !File.Exists(file.Path) && !Directory.Exists(file.Path);

    public bool Exists(string path) => File.Exists(path);

    public long? SizeOf(string path)
    {
        try { return new FileInfo(path) is { Exists: true } info ? info.Length : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Compares the two files byte by byte (stops at the first difference or at Stop); null when one cannot be
    /// read, so a doubt keeps the file (review D-05, inbox 64).</summary>
    public bool? SameContent(string kept, string other, CancellationToken stop)
    {
        // Reading an online-only file would download it (review D-15), and one that cannot be asked is a doubt.
        if (FileFacts.IsCloudOnly(kept) || FileFacts.IsCloudOnly(other)) return null;
        try
        {
            using var a = new FileStream(kept, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
            using var b = new FileStream(other, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
            if (a.Length != b.Length) return false;
            var x = new byte[1 << 16];
            var y = new byte[1 << 16];
            while (true)
            {
                if (stop.IsCancellationRequested) return null;
                var n = a.ReadAtLeast(x, x.Length, throwOnEndOfStream: false);
                var m = b.ReadAtLeast(y, y.Length, throwOnEndOfStream: false);
                if (n != m || !x.AsSpan(0, n).SequenceEqual(y.AsSpan(0, m))) return false;
                if (n == 0) return true;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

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
        // Windows' Recycle Bin call takes paths below 260 characters only; it would answer with a bare code (second review D-22).
        if (file.Path.Length >= 260)
            return new ActResult(ActKind.Failed, Reasons.PathTooLong);
        using (PartTimes.Time("Windows' Recycle Bin")) return GoneMeanwhile(recycleBin.Recycle(file.Path), file.Path);
    }

    public IReadOnlyList<FileResult> RemoveEmptyFolders(string folder, string keptFolder, IReadOnlySet<string> planned)
    {
        var results = new List<FileResult>();
        if (!Directory.Exists(folder) || Linked(folder)) return results;
        // Every folder of the tree, links and junctions left out (never entered, and they keep their parent non-empty).
        var all = new List<string>();
        var stack = new Stack<string>();
        stack.Push(folder);
        while (stack.Count > 0)
        {
            var d = stack.Pop();
            all.Add(d);
            try
            {
                foreach (var sub in Directory.EnumerateDirectories(d))
                    if (!Linked(sub)) stack.Push(sub);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Diag.Problem("batch", "folder not listed, so it stays " + Diag.P(d), ex); // it stays; its parent then too
            }
        }
        var held = planned.Select(Path.GetDirectoryName).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool PartOfCopy(string d) => held.Any(h => h.Equals(d, StringComparison.OrdinalIgnoreCase) || h.StartsWith(d + "\\", StringComparison.OrdinalIgnoreCase))
            || Directory.Exists(keptFolder + d[folder.Length..]);
        foreach (var d in all.OrderByDescending(d => d.Length))
        {
            try
            {
                if (Directory.EnumerateFileSystemEntries(d).Any())
                {
                    Diag.Info("batch", "folder stays, it still holds something " + Diag.P(d));
                    continue;
                }
                if (!PartOfCopy(d))
                {
                    Diag.Info("batch", "empty folder stays, it was not part of the copy " + Diag.P(d));
                    continue;
                }
                Directory.Delete(Win32Path(d), recursive: false); // only ever removes an empty folder
                results.Add(new(d, 0, Outcome.Done));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                results.Add(new(d, 0, Outcome.Failed, ex.Message)); // never fail silently
            }
        }
        return results;

        static bool Linked(string path) =>
            (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 && Cetox.Core.Space.SpaceScanner.IsLink(path, true);
    }

    /// <summary>A failure whose file is not there any more is "already gone", not an error (inbox 26).</summary>
    private static ActResult GoneMeanwhile(ActResult r, string path) =>
        r.Kind == ActKind.Failed && r.Reason != ShellRecycleBin.Lost && !File.Exists(path) && !Directory.Exists(path) ? new ActResult(ActKind.Gone) : r;

    /// <summary>
    /// The form Windows needs for a path of 260 characters or more in a direct call ("\\?\C:\…"). Without it Windows
    /// answers "cannot find the path specified" although the file is there: a held copy's path is about 90 characters
    /// longer than the original (owner's 0.5.1 log; L-05).
    /// </summary>
    internal static string Win32Path(string path) =>
        path.Length >= 248 && !path.StartsWith(@"\\", StringComparison.Ordinal) && path.Length > 2 && path[1] == ':' ? @"\\?\" + path : path;

    public ActResult Hold(PlannedFile file, string batchId, string drive)
    {
        using var source = Open(file.Path, file.Size, file.ChangedUtc, read: true, out var fail, out var facts);
        if (source is null) return fail;
        return GoneMeanwhile(MoveChecked(source, facts, HeldPath(drive, _sid, batchId, file.Path), drive, stop: stop), file.Path);
    }

    /// <summary>Tests only: called on the copying thread between writing a copy and checking it (HLD-01).</summary>
    [ThreadStatic]
    internal static Action<string>? CopyWritten;

    /// <summary>
    /// The one way Cetox moves a file between drives (holding and restoring): copy to "target.cetox-partial" while
    /// hashing, flush, read the copy back and compare length and SHA-256, give it the source's times, rename it to
    /// <paramref name="target"/> (never over an existing file, written through to the disk), then delete the source
    /// through its open handle. Any failure before that delete removes the partial copy, if this call made it, and
    /// leaves the source untouched.
    /// </summary>
    /// <param name="expectedSha256">When restoring: the fingerprint Cetox noted when it held the file. A held copy with
    /// other content is not put back (review 0.5, B1).</param>
    public static ActResult MoveChecked(SafeFileHandle source, OpenFacts facts, string target, string targetDrive, string? expectedSha256 = null,
        CancellationToken stop = default)
    {
        var partial = target + Partial;
        var made = false; // only a partial copy this call created is ever deleted (review 0.5, finding 7)
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            byte[] hash;
            var part = PartTimes.Time("copy");
            // The source is read through its handle with RandomAccess, never wrapped in a FileStream: closing a stream
            // closes its handle, and the original must be deleted through this very handle afterwards (0.5 CI run).
            // Buffered writes and one flush to the disk before the rename (write-through on every block made restoring
            // 20,000 files to the runner's C: eight times slower than holding them, 0.5 speed test).
            using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16))
            using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                made = true;
                // The copy is where it should be: no folder on the way was swapped for a link (second review 0.5, 3).
                if (!SamePlace(output.SafeFileHandle, partial)) throw new IOException(Reasons.TargetElsewhere);
                var buffer = new byte[1 << 16];
                long offset = 0;
                int read;
                while ((read = RandomAccess.Read(source, buffer, offset)) > 0)
                {
                    stop.ThrowIfCancellationRequested();
                    sha.AppendData(buffer, 0, read);
                    output.Write(buffer, 0, read);
                    offset += read;
                }
                part.Dispose();
                part = PartTimes.Time("flush");
                output.Flush(flushToDisk: true);
                part.Dispose();
                hash = sha.GetHashAndReset();
                if (output.Length != facts.Size) throw new IOException(Reasons.CopyLength);
            }
            var hex = Convert.ToHexString(hash);
            if (expectedSha256 is not null && !string.Equals(hex, expectedSha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException(Reasons.HeldNotOurs);
            CopyWritten?.Invoke(partial);
            part = PartTimes.Time("read back");
            var same = HashOf(partial, stop).AsSpan().SequenceEqual(hash);
            part.Dispose();
            if (!same) throw new IOException(Reasons.CopyDiffers);
            File.SetCreationTimeUtc(partial, facts.CreatedUtc);
            File.SetLastWriteTimeUtc(partial, facts.WrittenUtc);
            // Written through: the new name is on the disk before the original is deleted, so a power cut can never
            // leave the only good copy under its partial name (review 0.5, finding 4). Never over an existing file.
            part = PartTimes.Time("rename");
            var renamed = MoveFileExW(Win32Path(partial), Win32Path(target), MoveFileWriteThrough);
            var renameError = Marshal.GetLastWin32Error();
            part.Dispose();
            if (!renamed)
            {
                throw new IOException(new Win32Exception(renameError).Message, unchecked((int)0x80070000) | renameError);
            }
            made = false;
            var keep = (FileAttributes)facts.Attributes & (FileAttributes.ReadOnly | FileAttributes.Hidden | FileAttributes.System | FileAttributes.NotContentIndexed);
            if (keep != 0) try { File.SetAttributes(target, keep); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            if (MarkDeleted(source) is { } error)
            {
                TryDelete(target); // the source stays; the copy goes, so nothing is kept twice
                return new ActResult(ActKind.Failed, error);
            }
            return new ActResult(ActKind.Done, HeldAt: target, Sha256: hex);
        }
        catch (OperationCanceledException)
        {
            if (made) TryDelete(partial);
            return new ActResult(ActKind.Stopped, Reasons.StopWhileCopying);
        }
        catch (IOException ex) when (IsDiskFull(ex))
        {
            if (made) TryDelete(partial);
            return new ActResult(ActKind.DiskFull, Reasons.With(Reasons.DriveFull, targetDrive));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (made) TryDelete(partial);
            return new ActResult(ActKind.Failed, ex.Message);
        }
    }

    /// <summary>"D:\Cetox Holding\&lt;account&gt;\&lt;batch&gt;\files\C\Users\…": a mirror of the original path, one folder per batch.</summary>
    public static string HeldPath(string drive, string sid, string batchId, string original) =>
        Path.Join(HoldingStore.BatchFolder(drive, sid, batchId), "files", original[..1], original[3..]);

    private static byte[] HashOf(string path, CancellationToken stop)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, 1 << 16, FileOptions.SequentialScan);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[1 << 16];
        int read;
        while ((read = stream.Read(buffer)) > 0)
        {
            stop.ThrowIfCancellationRequested();
            sha.AppendData(buffer, 0, read);
        }
        return sha.GetHashAndReset();
    }

    /// <summary>Size and times of an open file, read through its handle.</summary>
    public readonly record struct OpenFacts(long Size, DateTime CreatedUtc, DateTime WrittenUtc, uint Attributes = 0);

    /// <summary>Opens a file exclusively without following links and checks it is still the expected file (size and,
    /// when given, changed time). Null with the reason when it cannot be used.</summary>
    public static SafeFileHandle? Open(string path, long size, DateTime? changedUtc, bool read, out ActResult fail, out OpenFacts facts)
    {
        using var timed = PartTimes.Time("open");
        fail = default;
        facts = default;
        var access = DeleteAccess | ReadAttributes | (read ? GenericRead : 0);
        var handle = CreateFileW(Win32Path(path), access, 0, IntPtr.Zero, OpenExisting, OpenReparsePoint | (read ? SequentialScan : 0), IntPtr.Zero);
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
        facts = new OpenFacts(length, FromFileTime(info.CreationTime), FromFileTime(info.LastWriteTime), info.FileAttributes);
        var changed = Changed(facts.WrittenUtc, facts.CreatedUtc);
        if (FileFacts.OnlineOnly((FileAttributes)info.FileAttributes))
        {
            // Made online-only since the review (review D-15): size and time are the same, reading it would download it.
            fail = new ActResult(ActKind.Gone, Reasons.OnlineOnly);
            handle.Dispose();
            return null;
        }
        if ((info.FileAttributes & (uint)FileAttributes.ReparsePoint) != 0 || (info.FileAttributes & (uint)FileAttributes.Directory) != 0
            || length != size || (changedUtc is { } expected && changed != expected))
        {
            fail = new ActResult(ActKind.Gone, Reasons.Changed);
            handle.Dispose();
            return null;
        }
        if (!SamePlace(handle, path))
        {
            // Links are not followed for the file itself, but a folder on the way could have become a junction, or the
            // path could run through a substituted drive: the file Windows opened is not where the list says (review 0.5, 9).
            fail = new ActResult(ActKind.Gone, FileResult.ElsewhereReason);
            handle.Dispose();
            return null;
        }
        if (info.NumberOfLinks > 1)
        {
            fail = new ActResult(ActKind.Failed, Reasons.HardLinks);
            handle.Dispose();
            return null;
        }
        return handle;
    }

    /// <summary>Whether a folder is really somewhere else: a link on the way to it, a network folder or a substituted drive
    /// (review D-17). A folder that cannot be opened is not called linked.</summary>
    public static bool IsElsewhere(string folder)
    {
        if (!Directory.Exists(folder)) return false;
        using var handle = CreateFileW(Win32Path(folder), ReadAttributes, ShareAll, IntPtr.Zero, OpenExisting, BackupSemantics, IntPtr.Zero);
        return !handle.IsInvalid && !SamePlace(handle, folder);
    }

    private const uint ShareAll = 0x7, BackupSemantics = 0x02000000;

    /// <summary>Whether the open file is the one at <paramref name="path"/>, by the path Windows reports for the handle
    /// (short 8.3 names in the given path are expanded first).</summary>
    internal static bool SamePlace(SafeFileHandle handle, string path)
    {
        var buffer = new char[Math.Max(1024, path.Length * 2 + 8)];
        var n = GetFinalPathNameByHandleW(handle, buffer, buffer.Length, 0);
        if (n > buffer.Length) { buffer = new char[n]; n = GetFinalPathNameByHandleW(handle, buffer, buffer.Length, 0); }
        if (n == 0 || n > buffer.Length) return false;
        var real = new string(buffer, 0, (int)n);
        if (!real.StartsWith(@"\\?\", StringComparison.Ordinal) || real.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) return false;
        real = real[4..];
        if (string.Equals(real, path, StringComparison.OrdinalIgnoreCase)) return true;
        var longer = new char[Math.Max(1024, path.Length * 2 + 8)];
        var m = GetLongPathNameW(Win32Path(path), longer, longer.Length);
        if (m == 0 || m >= longer.Length) return false;
        var full = new string(longer, 0, (int)m);
        if (full.StartsWith(@"\\?\", StringComparison.Ordinal)) full = full[4..];
        return string.Equals(real, full, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Marks the open file for deletion; Windows removes it when the handle closes. Null on success. A
    /// read-only file is deleted too where Windows allows it (Windows 10 1809 and later): the user listed it.</summary>
    private static string? MarkDeleted(SafeFileHandle handle)
    {
        var ex = new FileDispositionInfoEx { Flags = DispositionDelete | DispositionIgnoreReadOnly };
        if (SetFileInformationByHandle(handle, FileDispositionInfoExClass, ref ex, Marshal.SizeOf<FileDispositionInfoEx>())) return null;
        var code = Marshal.GetLastWin32Error();
        if (code is not (ErrorInvalidParameter or ErrorNotSupported or ErrorInvalidFunction)) return new Win32Exception(code).Message;
        var info = new FileDispositionInfo { DeleteFile = true }; // older Windows: the classic way
        return SetFileInformationByHandle(handle, FileDispositionInfoClass, ref info, Marshal.SizeOf<FileDispositionInfo>())
            ? null : new Win32Exception(Marshal.GetLastWin32Error()).Message;
    }

    private static DateTime FromFileTime(System.Runtime.InteropServices.ComTypes.FILETIME t) =>
        DateTime.FromFileTimeUtc(((long)(uint)t.dwHighDateTime << 32) | (uint)t.dwLowDateTime);

    private static bool IsDiskFull(IOException ex) => (ex.HResult & 0xFFFF) is ErrorDiskFull or ErrorHandleDiskFull;

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0) File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private const uint GenericRead = 0x80000000, DeleteAccess = 0x00010000, ReadAttributes = 0x0080;
    private const uint OpenExisting = 3, OpenReparsePoint = 0x00200000, SequentialScan = 0x08000000;
    private const int FileDispositionInfoClass = 4, FileDispositionInfoExClass = 21;
    private const uint DispositionDelete = 0x1, DispositionIgnoreReadOnly = 0x10, MoveFileWriteThrough = 0x8;
    private const int ErrorInvalidFunction = 1, ErrorNotSupported = 50, ErrorInvalidParameter = 87;
    private const int ErrorFileNotFound = 2, ErrorPathNotFound = 3, ErrorSharingViolation = 32, ErrorLockViolation = 33;
    private const int ErrorHandleDiskFull = 39, ErrorDiskFull = 112;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileDispositionInfo
    {
        [MarshalAs(UnmanagedType.U1)]
        public bool DeleteFile;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileDispositionInfoEx
    {
        public uint Flags;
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

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, ref FileDispositionInfoEx info, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, [Out] char[] path, int length, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetLongPathNameW(string shortPath, [Out] char[] longPath, int length);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileExW(string existing, string newName, uint flags);
}

/// <summary>Puts one file in Windows' Recycle Bin (implemented with the shell's own delete, Explorer's way).</summary>
public interface IRecycleBin
{
    ActResult Recycle(string path);
}
