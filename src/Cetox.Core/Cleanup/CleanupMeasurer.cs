using System.Security.Cryptography;
using Cetox.Core.Space;

namespace Cetox.Core.Cleanup;

/// <summary>One line under an item: a folder found, a big file (with its size and last change) or a set of copies
/// (<see cref="Copies"/> files of <see cref="Size"/> each; <see cref="Path"/> is one of them).</summary>
public sealed record CleanupEntry(string Path, long? Size = null, DateTime? Changed = null, int? Copies = null);

/// <summary>What one catalog place holds now. <see cref="NotReadable"/>: the place exists but this user may not look
/// inside (typical for Windows folders); its size is then unknown, never guessed.</summary>
/// <param name="LeftAlone">Files that fit, in a folder Cetox never touches (a cloud folder): not offered, and said.</param>
/// <param name="FoldersNotRead">Folders inside the place that could not be read (LOK-05): left alone, not counted, and said.</param>
/// <param name="NamesLeftOut">Files and folders whose name Windows itself cannot handle (ACT-08): not listed, and said.</param>
public sealed record CleanupItem(CleanupLocation Location, long Bytes, int Files, IReadOnlyList<CleanupEntry> Entries, bool NotReadable = false, bool LimitReached = false,
    int FoldersInUse = 0, int Linked = 0, int FoldersNotRead = 0, int NamesLeftOut = 0, int LeftAlone = 0)
{
    public bool IsEmpty => Bytes == 0 && !NotReadable;
}

/// <summary>What a walk left alone.</summary>
public sealed class WalkNotes
{
    /// <summary>Sub-folders a program may still use.</summary>
    public int InUse { get; set; }

    /// <summary>Folders that could not be read.</summary>
    public int NotRead => NotReadPaths.Count;

    public List<string> NotReadPaths { get; } = [];

    /// <summary>Files and folders whose name Windows itself cannot handle.</summary>
    public int OddNames => OddPaths.Count;

    public List<string> OddPaths { get; } = [];
}

/// <summary>A copied folder (owner's 0.10.0 test, inbox 49): two or more folders holding the same files under the same
/// names and sub-folders, with the same contents (SHA-256 of every file). <see cref="Files"/> are the paths relative to
/// each folder, <see cref="Size"/> the bytes of one copy.</summary>
public sealed record CopiedFolderSet(long Size, IReadOnlyList<string> Folders, IReadOnlyList<string> Files, IReadOnlyList<long> Sizes)
{
    /// <summary>Space the extra copies take (all but one).</summary>
    public long Extra => Size * (Folders.Count - 1);
}

/// <summary>What the duplicate finder found: copied folders, and single identical files outside them.
/// <see cref="LimitReached"/>: it stopped comparing at the reading limit, so there may be more (review P-02).</summary>
public sealed record DuplicateFind(IReadOnlyList<DuplicateSet> Files, IReadOnlyList<CopiedFolderSet> Folders, bool LimitReached = false)
{
    public long Extra => Files.Sum(s => s.Extra) + Folders.Sum(f => f.Extra);
}

/// <summary>A set of identical files: the same size and the same content (SHA-256).</summary>
public sealed record DuplicateSet(long Size, IReadOnlyList<string> Paths)
{
    /// <summary>Space the extra copies take (all but one).</summary>
    public long Extra => Size * (Paths.Count - 1);
}

/// <summary>One file as a walk saw it.</summary>
public sealed record WalkedFile(string Path, long Size, DateTime Changed, FileAttributes Attributes);

/// <summary>
/// One walk of the user's folders for everything a Look asks about them (second review F P-05): old downloads, big old
/// files, duplicates and OneDrive each walked the same trees before. Each outer folder is walked once, when it is first
/// asked for; the later readers get the same files. Used for one Look only and then thrown away.
/// </summary>
public sealed class SharedWalk(IEnumerable<string> roots)
{
    private readonly IReadOnlyList<string> _outer = CleanupMeasurer.OuterRoots(roots.Where(r => !IsLinkRoot(r)));
    private readonly Dictionary<string, List<WalkedFile>> _walked = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Folders in <paramref name="folders"/> that could not be read (LOK-05). Asked after <see cref="Under"/>.</summary>
    public int NotRead(IEnumerable<string> folders) => Count(folders, n => n.NotReadPaths);

    /// <summary>What the walk below <paramref name="folder"/> could not look at: closed folders and names Windows cannot handle.</summary>
    public IReadOnlyList<string> Skipped(string folder) => _notes.Values.SelectMany(n => n.NotReadPaths.Concat(n.OddPaths)).Where(p => Inside(p, folder)).ToList();

    private readonly Dictionary<string, WalkNotes> _notes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Files and folders below <paramref name="folders"/> left out of every list, because Windows itself cannot handle
    /// their names (ACT-08). Asked after <see cref="Under"/>.</summary>
    public int LeftOut(IEnumerable<string> folders) => Count(folders, n => n.OddPaths);

    private int Count(IEnumerable<string> folders, Func<WalkNotes, List<string>> which)
    {
        var outer = CleanupMeasurer.OuterRoots(folders).Select(f => Path.TrimEndingDirectorySeparator(Path.GetFullPath(f))).ToList();
        return _notes.Values.SelectMany(which).Distinct(StringComparer.OrdinalIgnoreCase).Count(p => outer.Any(f => Same(p, f) || Inside(p, f)));
    }

    /// <summary>Before the first folder was read: a file changed after this may differ from what the walk saw.</summary>
    public DateTime Started { get; } = DateTime.UtcNow;

    /// <summary>How many folders were really walked (tests).</summary>
    public int Walks => _walked.Count;

    /// <summary>Every file below <paramref name="folder"/>, by the same rules as <see cref="CleanupMeasurer.Walk"/>. A
    /// folder outside the shared ones is walked on its own.</summary>
    public IEnumerable<WalkedFile> Under(string folder, CancellationToken cancel = default)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var root = _outer.FirstOrDefault(r => Same(r, path) || Inside(path, r)) ?? path;
        // A folder that is itself a link is never followed, whoever asks for it.
        if (!Same(root, path) && IsLinkRoot(path)) return [];
        if (!_walked.TryGetValue(root, out var files))
        {
            files = [];
            var notes = _notes[root] = new WalkNotes();
            if (CleanupMeasurer.WalkFiles(root, cancel, files.Add, notes: notes).Denied) notes.NotReadPaths.Add(root); // kept only when it finished: Stop throws
            _walked[root] = files;
        }
        return Same(root, path) ? files : files.Where(f => Inside(f.Path, path));
    }

    /// <summary>A root that is itself a link (a OneDrive folder moved to another drive) is never walked, so it must not stand
    /// for the folders inside it: those are walked on their own, as without sharing (review 0.15, M1).</summary>
    private static bool IsLinkRoot(string root)
    {
        try { return Directory.Exists(root) && (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 && SpaceScanner.IsLink(root, true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool Inside(string path, string folder) =>
        path.StartsWith(Path.EndsInDirectorySeparator(folder) ? folder : folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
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
    /// <param name="elsewhere">Whether a folder of the place is really somewhere else (a link on the way to it).</param>
    public static CleanupItem Measure(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, CancellationToken cancel = default,
        IReadOnlyCollection<string>? running = null, Func<string, bool>? elsewhere = null)
    {
        var linked = 0; // folders of the place that are really somewhere else: not counted, said on the page (review D-17)
        long bytes = 0;
        var files = 0;
        var found = new List<CleanupEntry>();
        var unreadable = false;
        var notes = new WalkNotes(); // what was left alone: said on the page, so nothing seems lost (inbox 105, 153)
        var rule = QuietRule(loc, now, running, notes);
        foreach (var pattern in loc.Paths)
        {
            foreach (var path in CleanupCatalog.Expand(pattern, tokens))
            {
                if (elsewhere?.Invoke(path) == true) { linked++; continue; }
                found.Add(new CleanupEntry(path));
                if (File.Exists(path))
                {
                    try { bytes += new FileInfo(path).Length; files++; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { unreadable = true; }
                    continue;
                }
                var (b, f, denied) = Walk(path, loc.FilePattern, loc.OlderThan is { } age ? now - age : null, cancel,
                    skipSubfolder: rule, notes: notes);
                bytes += b;
                files += f;
                unreadable |= denied && f == 0;
            }
        }
        unreadable |= loc.Risk == CleanupRisk.AdminOnly && notes.NotRead > 0; // all of it may be in there: an administrator can look (LOK-06)
        return new CleanupItem(loc, bytes, files, found, unreadable && bytes == 0, FoldersInUse: notes.InUse, Linked: linked, FoldersNotRead: notes.NotRead, NamesLeftOut: notes.OddNames);
    }

    /// <summary>The rule for a place's direct sub-folders, or null when the place has none.</summary>
    /// <param name="notes">Counts the sub-folders left alone, and why.</param>
    public static Func<string, bool>? QuietRule(CleanupLocation loc, DateTimeOffset now, IReadOnlyCollection<string>? running, WalkNotes? notes = null) =>
        !loc.QuietSubfolders ? null : folder =>
        {
            var use = TempRules.Look(folder, now, running ?? []);
            if (use == FolderUse.InUse && notes is not null) notes.InUse++;
            if (use == FolderUse.NotReadable && notes is not null) notes.NotReadPaths.Add(folder);
            return use != FolderUse.Quiet;
        };

    /// <summary>Whether Windows itself can handle a name: it cuts a dot or a space at the end, so the name would stand for
    /// another file than it looks (ACT-08).</summary>
    public static bool PlainName(string name) => !name.EndsWith('.') && !name.EndsWith(' ');

    /// <summary>Sum of files under a folder. Returns whether the folder itself could not be opened.</summary>
    /// <param name="skipSubfolder">A direct sub-folder of <paramref name="root"/> for which it says true is not walked.</param>
    public static (long Bytes, int Files, bool Denied) Walk(string root, string? pattern, DateTimeOffset? olderThan, CancellationToken cancel,
        Action<string, long, DateTime>? each = null, Func<string, bool>? skipSubfolder = null, WalkNotes? notes = null) =>
        WalkFiles(root, cancel, each is null ? null : f => each(f.Path, f.Size, f.Changed), pattern, olderThan, skipSubfolder, notes);

    /// <summary>The walk itself; <paramref name="each"/> also gets the attributes.</summary>
    internal static (long Bytes, int Files, bool Denied) WalkFiles(string root, CancellationToken cancel, Action<WalkedFile>? each,
        string? pattern = null, DateTimeOffset? olderThan = null, Func<string, bool>? skipSubfolder = null, WalkNotes? notes = null)
    {
        long bytes = 0;
        var files = 0;
        var denied = false;
        var unread = 0;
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
                else notes?.NotReadPaths.Add(dir);
                if (unread++ < 20) Diagnostics.Diag.Problem("walk", "not read " + Diagnostics.Diag.P(dir), ex); // the first ones, then a count
                continue;
            }
            foreach (var e in entries)
            {
                if (e is FileInfo && (e.Attributes & CloudOnly) != 0) continue; // before the link check, which opens the file (second review)
                if ((e.Attributes & FileAttributes.ReparsePoint) != 0 && SpaceScanner.IsLink(e.FullName, e is DirectoryInfo)) continue;
                if (!PlainName(e.Name))
                {
                    if (notes is not null && (e is DirectoryInfo || pattern is null || FileSystemName(e.Name, pattern))) notes.OddPaths.Add(e.FullName);
                    continue;
                }
                if (e is DirectoryInfo)
                {
                    if (dir == root && skipSubfolder is not null && skipSubfolder(e.FullName)) continue; // a tool is using it
                    stack.Push(e.FullName);
                    continue;
                }
                if (e is not FileInfo f) continue;
                if (pattern is not null && !FileSystemName(f.Name, pattern)) continue;
                // "Changed" = the later of written and created: a file copied or unpacked yesterday keeps an old write time
                // (npm stamps 1985), yet it is in use (review 0.3, finding 4).
                var changed = f.LastWriteTimeUtc > f.CreationTimeUtc ? f.LastWriteTimeUtc : f.CreationTimeUtc;
                if (olderThan is { } limit && changed > limit.UtcDateTime) continue;
                bytes += f.Length;
                files++;
                each?.Invoke(new WalkedFile(f.FullName, f.Length, changed, f.Attributes));
            }
        }
        if (unread > 20) Diagnostics.Diag.Problem("walk", $"{unread:N0} folders not read under {Diagnostics.Diag.P(root)}");
        return (bytes, files, denied);
    }

    private static bool FileSystemName(string name, string pattern) =>
        System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: true);

    /// <summary>Files of at least <paramref name="minSize"/> not changed for <paramref name="untouched"/>, biggest first.</summary>
    public static IReadOnlyList<(string Path, long Size, DateTime Changed)> BigOldFiles(IEnumerable<string> roots, long minSize, TimeSpan untouched,
        DateTimeOffset now, CancellationToken cancel = default, SharedWalk? shared = null)
    {
        var list = new List<(string, long, DateTime)>();
        foreach (var root in OuterRoots(roots))
        {
            if (shared is null) Walk(root, null, now - untouched, cancel, (p, s, t) => { if (s >= minSize) list.Add((p, s, t)); });
            else list.AddRange(shared.Under(root, cancel).Where(f => f.Size >= minSize && f.Changed <= (now - untouched).UtcDateTime).Select(f => (f.Path, f.Size, f.Changed)));
        }
        return list.OrderByDescending(x => x.Item2).ToList();
    }

    /// <summary>Identical files of at least <paramref name="minSize"/>: grouped by size, then by a hash of the first
    /// 64 KB, then by a hash of the whole file. Most space first.</summary>
    /// <summary>At most this much is read to compare files; beyond it the sets found so far are shown (finding 5).</summary>
    public const long HashBudget = 20L << 30;

    public static IReadOnlyList<DuplicateSet> Duplicates(IEnumerable<string> roots, long minSize, CancellationToken cancel = default) =>
        FindDuplicates(roots, minSize, long.MaxValue, cancel).Files;

    /// <summary>
    /// Copied folders and identical files in one walk. A folder is a copy when another folder (not one of the roots
    /// themselves) has exactly the same files, names, sub-folders and contents, at least <paramref name="folderMin"/>
    /// bytes and two files; only the outermost copies are reported (a copied folder's sub-folders are part of it).
    /// Single files of at least <paramref name="minSize"/> are compared as before; a set that is just the same file in
    /// each copy of one copied folder is left out (the folder covers it).
    /// </summary>
    public static DuplicateFind FindDuplicates(IEnumerable<string> roots, long minSize, long folderMin, CancellationToken cancel = default, long readAtMost = HashBudget,
        SharedWalk? shared = null)
    {
        var outer = OuterRoots(roots);
        var all = new List<(string Path, long Size)>();
        var skipped = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // a file reached through two roots is one file
        foreach (var root in outer)
        {
            if (shared is null)
            {
                var notes = new WalkNotes();
                Walk(root, null, null, cancel, (p, s, _) => { if (seen.Add(p)) all.Add((p, s)); }, notes: notes);
                skipped.AddRange(notes.NotReadPaths.Concat(notes.OddPaths));
            }
            else
            {
                foreach (var f in shared.Under(root, cancel)) if (seen.Add(f.Path)) all.Add((f.Path, f.Size));
                skipped.AddRange(shared.Skipped(root));
            }
        }
        var budget = new long[] { readAtMost };
        var cache = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase); // whole-file hashes, read once
        var folders = folderMin == long.MaxValue ? [] : CopiedFolders(outer, all, folderMin, budget, cache, cancel)
            // A folder that holds something Cetox could not look at is not called a copy (review part 2, 12).
            .Select(f => f with { Folders = f.Folders.Where(d => !skipped.Any(s => s.StartsWith(d + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))).ToList() })
            .Where(f => f.Folders.Count > 1).ToList();

        var bySize = new Dictionary<long, List<string>>();
        foreach (var (p, s) in all)
        {
            if (s < minSize) continue;
            if (!bySize.TryGetValue(s, out var l)) bySize[s] = l = [];
            l.Add(p);
        }
        var sets = new List<DuplicateSet>();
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
                foreach (var whole in GroupByHash(group, 0, long.MaxValue, budget, cancel, cache).Where(g => g.Count > 1))
                    if (!folders.Any(f => Covers(f, whole))) sets.Add(new DuplicateSet(size, whole));
        }
        Diagnostics.Diag.Info("duplicates", $"{all.Count:N0} files walked; {folders.Count} copied folders ({folders.Sum(f => f.Files.Count):N0} files each set), "
            + $"{sets.Count} sets of single files of {minSize:N0} bytes or more; {readAtMost - budget[0]:N0} bytes read"
            + (budget[0] <= 0 ? "; reading limit reached, the rest was not compared" : "")
            + $"; {cache.Count(c => c.Value is null):N0} files could not be read (locked or gone)");
        return new DuplicateFind(sets.OrderByDescending(s => s.Extra).ToList(), folders, budget[0] <= 0);
    }

    /// <summary>The set is the same file in each copy of the folder set, and nothing else.</summary>
    private static bool Covers(CopiedFolderSet set, List<string> paths)
    {
        if (paths.Count != set.Folders.Count) return false;
        var folderOf = paths.Select(p => set.Folders.FirstOrDefault(f => p.StartsWith(f + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))).ToList();
        if (folderOf.Any(f => f is null) || folderOf.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Count) return false;
        return paths.Select((p, i) => p[(folderOf[i]!.Length + 1)..]).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1;
    }

    private static List<CopiedFolderSet> CopiedFolders(IReadOnlyList<string> roots, List<(string Path, long Size)> all, long folderMin,
        long[] budget, Dictionary<string, string?> cache, CancellationToken cancel)
    {
        var sep = Path.DirectorySeparatorChar;
        // Every folder under a root that holds files (directly or below), with its own files and sub-folders.
        var own = new Dictionary<string, List<(string Name, long Size)>>(StringComparer.OrdinalIgnoreCase);
        var subs = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var rootSet = roots.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (p, s) in all)
        {
            var dir = Path.GetDirectoryName(p)!;
            if (!own.TryGetValue(dir, out var l)) own[dir] = l = [];
            l.Add((Path.GetFileName(p), s));
            for (var d = dir; !rootSet.Contains(d) && Path.GetDirectoryName(d) is { } parent; d = parent)
            {
                if (!subs.TryGetValue(parent, out var set)) subs[parent] = set = new(StringComparer.OrdinalIgnoreCase);
                if (!set.Add(d)) break; // the rest of the way up is known already
            }
        }
        var dirs = own.Keys.Concat(subs.Keys).Concat(subs.Values.SelectMany(v => v)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(d => rootSet.Contains(d) || rootSet.Any(r => d.StartsWith(r + sep, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(d => d.Length).ToList();
        // A fingerprint of each folder's shape, from the bottom up: names and sizes of its files, names and fingerprints
        // of its sub-folders. Same fingerprint: the same tree (contents are checked below).
        var sig = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var bytes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var count = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in dirs)
        {
            cancel.ThrowIfCancellationRequested();
            var lines = new List<string>();
            long b = 0;
            var n = 0;
            foreach (var (name, size) in own.GetValueOrDefault(d) ?? [])
            {
                lines.Add("f|" + name.ToUpperInvariant() + "|" + size.ToString(System.Globalization.CultureInfo.InvariantCulture));
                b += size;
                n++;
            }
            foreach (var sub in subs.GetValueOrDefault(d) ?? [])
            {
                if (!sig.TryGetValue(sub, out var ss)) continue;
                lines.Add("d|" + Path.GetFileName(sub).ToUpperInvariant() + "|" + ss);
                b += bytes[sub];
                n += count[sub];
            }
            lines.Sort(StringComparer.Ordinal);
            sig[d] = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", lines))));
            bytes[d] = b;
            count[d] = n;
        }
        // Candidates: not a root, big enough, two files or more, the same shape as another folder. Biggest first, so a
        // copied folder is settled before its sub-folders.
        var groups = dirs.Where(d => !rootSet.Contains(d) && bytes[d] >= folderMin && count[d] >= 2)
            .GroupBy(d => sig[d], StringComparer.Ordinal).Where(g => g.Count() > 1)
            .OrderByDescending(g => bytes[g.First()]).ThenBy(g => g.Min(d => d.Length)).ToList();
        var found = new List<CopiedFolderSet>();
        var setOf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var holdsOne = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // folders above a found copy
        foreach (var g in groups)
        {
            if (budget[0] <= 0) break;
            // A folder inside a found copy is part of it; a folder holding a found copy would count it twice. Neither
            // is offered again, so no file is ever in two sets (review 0.11, 1).
            var members = g.Where(d => !setOf.ContainsKey(d) && !holdsOne.Contains(d)).ToList();
            if (members.Count < 2) continue;
            var rel = Files(members[0], own, subs).Select(f => (Rel: f.Path[(members[0].Length + 1)..], f.Size))
                .OrderBy(f => f.Rel, StringComparer.OrdinalIgnoreCase).ToList();
            // The contents: every file of each copy, compared whole. A copy that differs anywhere is not a copy.
            var byContent = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var m in members)
            {
                var hashes = new System.Text.StringBuilder();
                var ok = true;
                foreach (var (r, size) in rel)
                {
                    if (budget[0] <= 0 || Hash(Path.Join(m, r), 0, long.MaxValue, budget, cancel, cache) is not { } h) { ok = false; break; }
                    hashes.Append(h).Append('|');
                }
                if (!ok) continue; // locked, gone or out of budget: this folder is not offered (L-03)
                var key = hashes.ToString();
                if (!byContent.TryGetValue(key, out var list)) byContent[key] = list = [];
                list.Add(m);
            }
            foreach (var same in byContent.Values.Where(v => v.Count > 1))
            {
                var ordered = same.OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
                foreach (var d in ordered)
                {
                    MarkTree(d, found.Count, setOf, subs);
                    for (var up = Path.GetDirectoryName(d); up is not null && !rootSet.Contains(up); up = Path.GetDirectoryName(up)) holdsOne.Add(up);
                }
                found.Add(new CopiedFolderSet(bytes[ordered[0]], ordered, rel.Select(f => f.Rel).ToList(), rel.Select(f => f.Size).ToList()));
            }
        }
        return found.OrderByDescending(f => f.Extra).ToList();
    }

    private static void MarkTree(string dir, int id, Dictionary<string, int> setOf, Dictionary<string, HashSet<string>> subs)
    {
        setOf[dir] = id;
        foreach (var sub in subs.GetValueOrDefault(dir) ?? []) MarkTree(sub, id, setOf, subs);
    }

    private static IEnumerable<(string Path, long Size)> Files(string dir, Dictionary<string, List<(string Name, long Size)>> own, Dictionary<string, HashSet<string>> subs)
    {
        foreach (var (name, size) in own.GetValueOrDefault(dir) ?? []) yield return (Path.Join(dir, name), size);
        foreach (var sub in subs.GetValueOrDefault(dir) ?? [])
            foreach (var f in Files(sub, own, subs)) yield return f;
    }

    /// <summary>Roots that exist, are on this PC (not a network share: reading over the network is slow and loads
    /// the server) and do not lie inside another root (finding 6).</summary>
    public static IReadOnlyList<string> OuterRoots(IEnumerable<string> roots)
    {
        var list = roots.Where(r => !r.StartsWith(@"\\", StringComparison.Ordinal) && Directory.Exists(r))
            .Select(r => Path.TrimEndingDirectorySeparator(Path.GetFullPath(r))).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Where(r => !list.Any(o => o != r && r.StartsWith(o + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))).ToList();
    }

    private static List<List<string>> GroupByHash(IEnumerable<string> paths, long offset, long length, long[] budget, CancellationToken cancel,
        Dictionary<string, string?>? cache = null)
    {
        var groups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var p in paths)
        {
            cancel.ThrowIfCancellationRequested();
            if (budget[0] <= 0) break;
            var h = Hash(p, offset, length, budget, cancel, cache);
            if (h is null) continue; // locked or gone: skipped, never forced (L-03)
            if (!groups.TryGetValue(h, out var l)) groups[h] = l = [];
            l.Add(p);
        }
        return groups.Values.ToList();
    }

    private static string? Hash(string path, long offset, long length, long[] budget, CancellationToken cancel, Dictionary<string, string?>? cache = null)
    {
        var whole = offset == 0 && length == long.MaxValue && cache is not null;
        if (whole && cache!.TryGetValue(path, out var known)) return known;
        var h = HashOnce(path, offset, length, budget, cancel);
        if (whole) cache![path] = h;
        return h;
    }

    [ThreadStatic]
    private static byte[]? _hashBuffer;

    private static string? HashOnce(string path, long offset, long length, long[] budget, CancellationToken cancel)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan);
            stream.Position = Math.Min(offset, stream.Length);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = _hashBuffer ??= new byte[1 << 16]; // one per search thread, not one per file (second review P-05)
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
        long minSize, TimeSpan untouched, DateTimeOffset now, CancellationToken cancel = default, IReadOnlyCollection<string>? usedPaths = null, WalkNotes? notes = null)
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
                // Something in it still runs or starts (a service, a startup entry, an uninstaller): not left behind.
                if (usedPaths is not null && usedPaths.Any(u => u.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))) continue;
                // One folder Windows will not let us read (an administrator's or a service's) is skipped; it must
                // never make the whole place unreadable (inbox 38: the section showed nothing on the owner's PC).
                try
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0 && SpaceScanner.IsLink(folder, true)) continue;
                    DateTime newest = Directory.GetCreationTimeUtc(folder);
                    var userData = false;
                    var mine = new WalkNotes();
                    var (bytes, _, denied) = Walk(folder, null, null, cancel, (p, _, t) =>
                    {
                        if (t > newest) newest = t;
                        if (UserDataKinds.Contains(Path.GetExtension(p))) userData = true;
                    }, notes: mine);
                    // A folder that holds saved games, a password safe, mail or a database is never offered as a
                    // leftover: its program may live on outside the uninstall list (review D-08).
                    if (!denied && !userData && bytes >= minSize && newest < (now - untouched).UtcDateTime)
                    {
                        list.Add((folder, bytes));
                        notes?.NotReadPaths.AddRange(mine.NotReadPaths);
                        notes?.OddPaths.AddRange(mine.OddPaths);
                    }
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

    /// <summary>File kinds that hold the user's own data (saved games, password safes, mail, databases): a folder with
    /// one of them is not called a leftover (review D-08).</summary>
    public static readonly HashSet<string> UserDataKinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ".sav", ".kdbx", ".kdb", ".pst", ".ost", ".sqlite", ".sqlite3", ".db", ".mdb", ".accdb", ".wallet",
    };

    /// <summary>
    /// The names a Store (MSIX) package goes by, from its full name ("SpotifyAB.SpotifyMusic_1.2.3.0_x64__zpdnekdrzrea0"):
    /// the package name and each of its dotted parts of at least five letters ("SpotifyAB", "SpotifyMusic"). Store apps
    /// have no uninstall entry, so without these their AppData folders looked left behind (review D-08).
    /// </summary>
    public static IEnumerable<string> StorePackageNames(IEnumerable<string> fullNames)
    {
        foreach (var full in fullNames)
        {
            var name = full.Split('_')[0];
            if (name.Length == 0) continue;
            yield return name;
            foreach (var part in name.Split('.').Where(p => Normal(p).Length >= 5)) yield return part;
        }
    }

    private static string Normal(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
