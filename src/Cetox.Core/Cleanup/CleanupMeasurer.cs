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
    /// <param name="running">Running programs' names, for <see cref="CleanupLocation.QuietSubfolders"/> (none: empty).</param>
    public static CleanupItem Measure(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, CancellationToken cancel = default,
        IReadOnlyCollection<string>? running = null)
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
                var (b, f, denied) = Walk(path, loc.FilePattern, loc.OlderThan is { } age ? now - age : null, cancel,
                    skipSubfolder: QuietRule(loc, now, running));
                bytes += b;
                files += f;
                unreadable |= denied && f == 0;
            }
        }
        return new CleanupItem(loc, bytes, files, found, unreadable && bytes == 0);
    }

    /// <summary>Sum of files under a folder. Returns whether the folder itself could not be opened.</summary>
    /// <summary>The rule for a place's direct sub-folders, or null when the place has none.</summary>
    public static Func<string, bool>? QuietRule(CleanupLocation loc, DateTimeOffset now, IReadOnlyCollection<string>? running) =>
        loc.QuietSubfolders ? folder => TempRules.InUse(folder, now, running ?? []) : null;

    /// <param name="skipSubfolder">A direct sub-folder of <paramref name="root"/> for which it says true is not walked.</param>
    public static (long Bytes, int Files, bool Denied) Walk(string root, string? pattern, DateTimeOffset? olderThan, CancellationToken cancel,
        Action<string, long, DateTime>? each = null, Func<FileAttributes, bool>? include = null, Func<string, bool>? skipSubfolder = null)
    {
        long bytes = 0;
        var files = 0;
        var denied = false;
        // A place that is itself a junction or link points elsewhere: not walked (review 0.3, finding 11).
        if (Directory.Exists(root) && (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 && SpaceScanner.IsLink(root, true))
            return (0, 0, false);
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
                if (e is DirectoryInfo)
                {
                    if (dir == root && skipSubfolder is not null && skipSubfolder(e.FullName)) continue; // a tool is using it
                    stack.Push(e.FullName);
                    continue;
                }
                if (e is not FileInfo f || (f.Attributes & CloudOnly) != 0) continue;
                if (include is not null && !include(f.Attributes)) continue;
                if (pattern is not null && !FileSystemName(f.Name, pattern)) continue;
                // "Changed" = the later of written and created: a file copied or unpacked yesterday keeps an old write time
                // (npm stamps 1985), yet it is in use (review 0.3, finding 4).
                var changed = f.LastWriteTimeUtc > f.CreationTimeUtc ? f.LastWriteTimeUtc : f.CreationTimeUtc;
                if (olderThan is { } limit && changed > limit.UtcDateTime) continue;
                bytes += f.Length;
                files++;
                each?.Invoke(f.FullName, f.Length, changed);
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
        foreach (var root in OuterRoots(roots))
            Walk(root, null, now - untouched, cancel, (p, s, t) => { if (s >= minSize) list.Add((p, s, t)); });
        return list.OrderByDescending(x => x.Item2).ToList();
    }

    /// <summary>Identical files of at least <paramref name="minSize"/>: grouped by size, then by a hash of the first
    /// 64 KB, then by a hash of the whole file. Most space first.</summary>
    /// <summary>At most this much is read to compare files; beyond it the sets found so far are shown (finding 5).</summary>
    public const long HashBudget = 20L << 30;

    public static IReadOnlyList<DuplicateSet> Duplicates(IEnumerable<string> roots, long minSize, CancellationToken cancel = default)
    {
        var bySize = new Dictionary<long, List<string>>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // a file reached through two roots is one file
        foreach (var root in OuterRoots(roots))
            Walk(root, null, null, cancel, (p, s, _) =>
            {
                if (s < minSize || !seen.Add(p)) return;
                if (!bySize.TryGetValue(s, out var l)) bySize[s] = l = [];
                l.Add(p);
            });
        var sets = new List<DuplicateSet>();
        var budget = new long[] { HashBudget };
        foreach (var (size, paths) in bySize.Where(kv => kv.Value.Count > 1).OrderByDescending(kv => kv.Key))
        {
            if (budget[0] <= 0) break;
            // Cheap checks first: the first 64 KB, then 64 KB from the middle and the end (disk images share headers),
            // the whole file only when all three agree.
            var candidates = GroupByHash(paths, 0, 64 * 1024, budget, cancel).Where(g => g.Count > 1)
                .SelectMany(g => GroupByHash(g, Math.Max(0, size / 2 - 32 * 1024), 64 * 1024, budget, cancel)).Where(g => g.Count > 1)
                .SelectMany(g => GroupByHash(g, Math.Max(0, size - 64 * 1024), 64 * 1024, budget, cancel)).Where(g => g.Count > 1)
                .ToList();
            foreach (var group in candidates)
                foreach (var whole in GroupByHash(group, 0, long.MaxValue, budget, cancel).Where(g => g.Count > 1))
                    sets.Add(new DuplicateSet(size, whole));
        }
        return sets.OrderByDescending(s => s.Extra).ToList();
    }

    /// <summary>Roots that exist, are on this PC (not a network share: reading over the network is slow and loads
    /// the server) and do not lie inside another root (finding 6).</summary>
    public static IReadOnlyList<string> OuterRoots(IEnumerable<string> roots)
    {
        var list = roots.Where(r => !r.StartsWith(@"\\", StringComparison.Ordinal) && Directory.Exists(r))
            .Select(r => Path.TrimEndingDirectorySeparator(Path.GetFullPath(r))).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Where(r => !list.Any(o => o != r && r.StartsWith(o + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))).ToList();
    }

    private static List<List<string>> GroupByHash(IEnumerable<string> paths, long offset, long length, long[] budget, CancellationToken cancel)
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var p in paths)
        {
            cancel.ThrowIfCancellationRequested();
            if (budget[0] <= 0) break;
            var h = Hash(p, offset, length, budget, cancel);
            if (h is null) continue; // locked or gone: skipped, never forced (L-03)
            if (!groups.TryGetValue(h, out var l)) groups[h] = l = [];
            l.Add(p);
        }
        return groups.Values.ToList();
    }

    private static string? Hash(string path, long offset, long length, long[] budget, CancellationToken cancel)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
            stream.Position = Math.Min(offset, stream.Length);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1 << 16];
            long left = length;
            int read;
            while (left > 0 && (read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, left))) > 0)
            {
                cancel.ThrowIfCancellationRequested(); // Stop works inside a big file too
                sha.AppendData(buffer, 0, read);
                left -= read;
                budget[0] -= read;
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
                // One folder Windows will not let us read (an administrator's or a service's) is skipped; it must
                // never make the whole place unreadable (inbox 38: the section showed nothing on the owner's PC).
                try
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0 && SpaceScanner.IsLink(folder, true)) continue;
                    DateTime newest = Directory.GetCreationTimeUtc(folder);
                    var (bytes, _, denied) = Walk(folder, null, null, cancel, (_, _, t) => { if (t > newest) newest = t; });
                    if (!denied && bytes >= minSize && newest < (now - untouched).UtcDateTime) list.Add((folder, bytes));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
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
        // Shared tool folders that no uninstall entry names, and places the catalog measures already (finding 4).
        "npm", "pnpm", "nvm", "Arduino15", "ms-playwright", "pypoetry", "Python", "Spotify", "discord", "Slack", "Code",
        "JetBrains", "GitHubDesktop", "Docker", "Docker Desktop", "fontconfig", "CEF", "Electron",
    };

    private static string Normal(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
