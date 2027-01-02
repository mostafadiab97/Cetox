using System.Collections.Concurrent;
using System.Security.Cryptography;
using Cetox.Core.Cleanup;

namespace Cetox.Core.Actions;

/// <summary>
/// Finds ticked files of the same content of which no copy would stay (DUP-11, D-090). In the lists of single files ("Old
/// downloads", "Big old files") the user may tick every copy, and is warned. "Duplicate files" has its own, strict rule
/// (<see cref="DuplicateRules.RemovesAKeptCopy"/>). What was read once is remembered, so another tick costs nothing.
/// </summary>
/// <param name="read">The fingerprint of a file's first bytes (path, how many at most); null when it cannot be compared. Default: from disk.</param>
public sealed class LastCopies(Func<string, long, CancellationToken, string?>? read = null)
{
    /// <summary>Most files of the same size differ at their beginning already.</summary>
    private const long Head = 64 << 10;

    private readonly Func<string, long, CancellationToken, string?> _read = read ?? FromDisk;
    private readonly ConcurrentDictionary<(string Path, DateTime Changed, bool Whole), string?> _prints = new();

    private static bool InSingleList(PlannedFile f) =>
        f is { Size: > 0, KeepCopy: null, CopyFolder: null, PlaceId: CleanupCatalog.OldDownloads or CleanupCatalog.BigOldFiles };

    /// <summary>At once, without reading a file: ticked files that may be the same, because they have the same size.</summary>
    public static IReadOnlyList<IReadOnlyList<PlannedFile>> MayBe(IReadOnlyList<PlannedFile> planned) =>
        planned.Where(InSingleList).DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase).GroupBy(f => f.Size).Where(g => g.Count() > 1)
            .Select(g => (IReadOnlyList<PlannedFile>)[.. g]).ToList();

    /// <summary>The groups of ticked files with the same content of which no copy stays.</summary>
    /// <param name="planned">Everything that would go now.</param>
    /// <param name="known">Every other file Cetox knows of (path, size), ticked or not.</param>
    public IReadOnlyList<IReadOnlyList<PlannedFile>> Find(IReadOnlyList<PlannedFile> planned, IEnumerable<(string Path, long Size)> known, CancellationToken cancel) =>
        Find(planned, known, (path, size, changed, whole) =>
        {
            cancel.ThrowIfCancellationRequested();
            whole |= size <= Head;
            if (_prints.TryGetValue(Key(path, changed, whole), out var print)) return print;
            print = _read(path, whole ? long.MaxValue : Head, cancel);
            cancel.ThrowIfCancellationRequested(); // what a stopped reading gives is never remembered
            return _prints[Key(path, changed, whole)] = print;
        });

    /// <summary>As <see cref="Find(IReadOnlyList{PlannedFile}, IEnumerable{ValueTuple{string, long}}, CancellationToken)"/>, but only from
    /// what was read before; null when a file would have to be read.</summary>
    public IReadOnlyList<IReadOnlyList<PlannedFile>>? Remembered(IReadOnlyList<PlannedFile> planned, IEnumerable<(string Path, long Size)> known)
    {
        var missing = false;
        var found = Find(planned, known, (path, size, changed, whole) =>
        {
            if (_prints.TryGetValue(Key(path, changed, whole || size <= Head), out var print)) return print;
            missing = true;
            return null;
        });
        return missing ? null : found;
    }

    /// <summary>Ticked files of the same size of which at least one could not be compared (locked, or only online): they are not called
    /// identical, and that is said (NEV-06). Asked after <see cref="Find(IReadOnlyList{PlannedFile}, IEnumerable{ValueTuple{string, long}}, CancellationToken)"/>.</summary>
    public IReadOnlyList<IReadOnlyList<PlannedFile>> NotCompared(IReadOnlyList<PlannedFile> planned) =>
        MayBe(planned).Where(g => g.Any(f => Failed(f, false) || Failed(f, true))).ToList();

    private bool Failed(PlannedFile f, bool whole) => _prints.TryGetValue(Key(f.Path, f.ChangedUtc, whole), out var print) && print is null;

    /// <summary>A file changed since is another file; of one that stays only the path is known.</summary>
    private static (string, DateTime, bool) Key(string path, DateTime changed, bool whole) => (path.ToUpperInvariant(), changed, whole);

    private static List<IReadOnlyList<PlannedFile>> Find(IReadOnlyList<PlannedFile> planned, IEnumerable<(string Path, long Size)> known,
        Func<string, long, DateTime, bool, string?> print)
    {
        var groups = MayBe(planned);
        var found = new List<IReadOnlyList<PlannedFile>>();
        if (groups.Count == 0) return found;
        var sizes = groups.Select(g => g[0].Size).ToHashSet();
        var going = planned.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var staying = known.Concat(planned.Where(f => f.KeepCopy is not null).Select(f => (Path: f.KeepCopy!, f.Size)))
            .Where(f => sizes.Contains(f.Size) && !going.Contains(f.Path)).DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToLookup(f => f.Size, f => f.Path);
        foreach (var group in groups)
        {
            var size = group[0].Size;
            foreach (var alike in Same(group, f => print(f.Path, size, f.ChangedUtc, false)))
                foreach (var same in Same(alike, f => print(f.Path, size, f.ChangedUtc, true)))
                {
                    var (head, whole) = (print(same[0].Path, size, same[0].ChangedUtc, false), print(same[0].Path, size, same[0].ChangedUtc, true));
                    if (!staying[size].Any(p => print(p, size, default, false) == head && print(p, size, default, true) == whole)) found.Add(same);
                }
        }
        return found;
    }

    private static List<IReadOnlyList<PlannedFile>> Same(IReadOnlyList<PlannedFile> files, Func<PlannedFile, string?> print) =>
        files.Select(f => (File: f, Print: print(f))).Where(x => x.Print is not null).GroupBy(x => x.Print, x => x.File).Where(g => g.Count() > 1)
            .Select(g => (IReadOnlyList<PlannedFile>)[.. g]).ToList();

    /// <summary>The names for the warning: each with its folder, a few groups, never a list that fills the page.</summary>
    public static string Names(TextSet t, IReadOnlyList<IReadOnlyList<PlannedFile>> groups)
    {
        const int groupsShown = 3, filesShown = 4;
        var text = string.Join("; ", groups.Take(groupsShown).Select(g => string.Join(", ", g.Take(filesShown).Select(Name))));
        var more = groups.Sum(g => g.Count) - groups.Take(groupsShown).Sum(g => Math.Min(g.Count, filesShown));
        return more == 0 ? text : text + " " + t.AndMoreFiles(more);
    }

    private static string Name(PlannedFile f)
    {
        var parts = f.Path.Split('\\', '/');
        return parts.Length < 2 ? f.Path : $"\"{parts[^1]}\" ({parts[^2]})";
    }

    private static string? FromDisk(string path, long atMost, CancellationToken cancel)
    {
        try
        {
            if (CleanupMeasurer.OnlineOnly(File.GetAttributes(path))) return null; // reading it would download it
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[256 << 10];
            int n;
            while (atMost > 0 && (n = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, atMost))) > 0)
            {
                cancel.ThrowIfCancellationRequested();
                sha.AppendData(buffer, 0, n);
                atMost -= n;
            }
            return Convert.ToHexString(sha.GetHashAndReset());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
