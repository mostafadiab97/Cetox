using System.Security.Cryptography;
using Cetox.Core.Space;

namespace Cetox.Core.Cleanup;

/// <summary>One line under an item: a folder found, a big file (with its size and last change) or a set of copies
/// (<see cref="Copies"/> files of <see cref="Size"/> each; <see cref="Path"/> is one of them).</summary>
public sealed record CleanupEntry(string Path, long? Size = null, DateTime? Changed = null, int? Copies = null);

/// <summary>What one catalog place holds now. <see cref="NotReadable"/>: the place exists but this user may not look
/// inside (typical for Windows folders); its size is then unknown, never guessed.</summary>
public sealed record CleanupItem(CleanupLocation Location, long Bytes, int Files, IReadOnlyList<CleanupEntry> Entries, bool NotReadable = false)
{
    public bool IsEmpty => Bytes == 0 && !NotReadable;
}

/// <summary>A set of identical files: the same size and the same content (SHA-256).</summary>
public sealed record DuplicateSet(long Size, IReadOnlyList<string> Paths)
{
    /// <summary>Space the extra copies take (all but one).</summary>
    public long Extra => Size * (Paths.Count - 1);
}

/// <summary>
/// Measures catalog places without changing anything. Folders are walked like the space scanner (junctions and links
/// not followed, unreadable folders counted, cloud-only files skipped so nothing is downloaded). Only the duplicate
/// finder reads file contents, and only of files that are on the disk.
/// </summary>
public static class CleanupMeasurer
{
    private const FileAttributes CloudOnly = FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;

    /// <summary>A normal catalog place: total of the files (matching the pattern, older than the limit) in its folders.</summary>
    public static CleanupItem Measure(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, CancellationToken cancel = default)
    {
        long bytes = 0;
        var files = 0;
        var found = new List<CleanupEntry>();
        var unreadable = false;
        foreach (var pattern in loc.Paths)
        {
            foreach (var path in CleanupCatalog.Expand(pattern, tokens))
            {
                found.Add(new CleanupEntry(path));
                if (File.Exists(path))
                {
                    try { bytes += new FileInfo(path).Length; files++; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { unreadable = true; }
                    continue;
                }
                var (b, f, denied) = Walk(path, loc.FilePattern, loc.OlderThan is { } age ? now - age : null, cancel);
                bytes += b;
                files += f;
                unreadable |= denied && f == 0;
            }
        }
        return new CleanupItem(loc, bytes, files, found, unreadable && bytes == 0);
    }

    /// <summary>Sum of files under a folder. Returns whether the folder itself could not be opened.</summary>
    public static (long Bytes, int Files, bool Denied) Walk(string root, string? pattern, DateTimeOffset? olderThan, CancellationToken cancel,
        Action<string, long, DateTime>? each = null, Func<FileAttributes, bool>? include = null)
    {
        long bytes = 0;
        var files = 0;
        var denied = false;
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            cancel.ThrowIfCancellationRequested();
            var dir = stack.Pop();
            IEnumerable<FileSystemInfo> entries;
            try
            {
                entries = new DirectoryInfo(dir).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = 0, RecurseSubdirectories = false }).ToList();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            {
                if (dir == root) denied = true;
                continue;
            }
            foreach (var e in entries)
            {
                if ((e.Attributes & FileAttributes.ReparsePoint) != 0 && SpaceScanner.IsLink(e.FullName, e is DirectoryInfo)) continue;
                if (e is DirectoryInfo) { stack.Push(e.FullName); continue; }
                if (e is not FileInfo f || (f.Attributes & CloudOnly) != 0) continue;
                if (include is not null && !include(f.Attributes)) continue;
                if (pattern is not null && !FileSystemName(f.Name, pattern)) continue;
                if (olderThan is { } limit && f.LastWriteTimeUtc > limit.UtcDateTime) continue;
                bytes += f.Length;
                files++;
                each?.Invoke(f.FullName, f.Length, f.LastWriteTimeUtc);
            }
        }
        return (bytes, files, denied);
    }

    private static bool FileSystemName(string name, string pattern) =>
        System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: true);

    /// <summary>Files of at least <paramref name="minSize"/> not changed for <paramref name="untouched"/>, biggest first.</summary>
    public static IReadOnlyList<(string Path, long Size, DateTime Changed)> BigOldFiles(IEnumerable<string> roots, long minSize, TimeSpan untouched,
        DateTimeOffset now, CancellationToken cancel = default)
    {
        var list = new List<(string, long, DateTime)>();
        foreach (var root in roots.Where(Directory.Exists))
            Walk(root, null, now - untouched, cancel, (p, s, t) => { if (s >= minSize) list.Add((p, s, t)); });
        return list.OrderByDescending(x => x.Item2).ToList();
    }

    /// <summary>Identical files of at least <paramref name="minSize"/>: grouped by size, then by a hash of the first
    /// 64 KB, then by a hash of the whole file. Most space first.</summary>
    public static IReadOnlyList<DuplicateSet> Duplicates(IEnumerable<string> roots, long minSize, CancellationToken cancel = default)
    {
        var bySize = new Dictionary<long, List<string>>();
        foreach (var root in roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
            Walk(root, null, null, cancel, (p, s, _) =>
            {
                if (s < minSize) return;
                if (!bySize.TryGetValue(s, out var l)) bySize[s] = l = [];
                l.Add(p);
            });
        var sets = new List<DuplicateSet>();
        foreach (var (size, paths) in bySize.Where(kv => kv.Value.Count > 1))
        {
            foreach (var first in GroupByHash(paths, 64 * 1024, cancel).Where(g => g.Count > 1))
                foreach (var whole in GroupByHash(first, long.MaxValue, cancel).Where(g => g.Count > 1))
                    sets.Add(new DuplicateSet(size, whole));
        }
        return sets.OrderByDescending(s => s.Extra).ToList();
    }

    private static IEnumerable<List<string>> GroupByHash(IEnumerable<string> paths, long length, CancellationToken cancel)
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var p in paths)
        {
            cancel.ThrowIfCancellationRequested();
            var h = Hash(p, length);
            if (h is null) continue; // locked or gone: skipped, never forced (L-03)
            if (!groups.TryGetValue(h, out var l)) groups[h] = l = [];
            l.Add(p);
        }
        return groups.Values;
    }

    private static string? Hash(string path, long length)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1 << 16];
            long left = length;
            int read;
            while (left > 0 && (read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, left))) > 0)
            {
                sha.AppendData(buffer, 0, read);
                left -= read;
            }
            return Convert.ToHexString(sha.GetHashAndReset());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Folders in AppData that no installed program's name or publisher matches, at least
    /// <paramref name="minSize"/> and untouched for <paramref name="untouched"/>. A guess: shown as "check first".</summary>
    public static IReadOnlyList<(string Path, long Size)> Leftovers(IEnumerable<string> appDataRoots, IReadOnlyCollection<string> installedNames,
        long minSize, TimeSpan untouched, DateTimeOffset now, CancellationToken cancel = default)
    {
        var known = installedNames.Select(Normal).Where(n => n.Length >= 3).ToList();
        var list = new List<(string, long)>();
        foreach (var root in appDataRoots.Where(Directory.Exists))
        {
            string[] folders;
            try { folders = Directory.GetDirectories(root); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var folder in folders)
            {
                var name = Normal(Path.GetFileName(folder));
                if (name.Length < 3 || KeptFolders.Contains(Path.GetFileName(folder)) || known.Any(k => k.Contains(name, StringComparison.Ordinal) || name.Contains(k, StringComparison.Ordinal)))
                    continue;
                DateTime newest = DateTime.MinValue;
                var (bytes, _, _) = Walk(folder, null, null, cancel, (_, _, t) => { if (t > newest) newest = t; });
                if (bytes >= minSize && newest < (now - untouched).UtcDateTime) list.Add((folder, bytes));
            }
        }
        return list.OrderByDescending(x => x.Item2).ToList();
    }

    /// <summary>AppData folders that belong to Windows or to shared tools, never "left behind".</summary>
    public static readonly HashSet<string> KeptFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft", "Packages", "Temp", "Programs", "Comms", "ConnectedDevicesPlatform", "D3DSCache", "PlaceholderTileLogoFolder",
        "Publishers", "VirtualStore", "CrashDumps", "Adobe", "Google", "Mozilla", "npm-cache", "pip", "Yarn", "NuGet", "Cetox",
        "IsolatedStorage", "Intel", "NVIDIA", "AMD", "Apple", "Microsoft_Corporation", "SquirrelTemp", "Downloaded Installations",
    };

    private static string Normal(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
