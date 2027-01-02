using Cetox.Core.Actions;
using Cetox.Core.Cleanup;

namespace Cetox.Windows;

/// <summary>
/// The duplicate search reads up to 20 GB, so it runs once per Look; the review takes that result (review P-01). It is
/// taken only when every file in it still has the same size and time and no copied folder gained or lost anything;
/// otherwise the search runs again. The byte-for-byte comparison just before a copy goes is not touched by this.
/// Kept in memory only.
/// </summary>
public static class DuplicateCache
{
    private sealed record Kept(string Roots, DuplicateFind Found, Dictionary<string, (long Size, DateTime Changed)> Stamps);

    private static volatile Kept? _last;

    /// <param name="fresh">True for a Look: always searches.</param>
    public static DuplicateFind Find(IReadOnlyList<string> roots, long minSize, long folderMin, bool fresh, CancellationToken cancel, SharedWalk? shared = null)
    {
        var key = string.Join('|', roots.Append($"{minSize}").Append($"{folderMin}"));
        if (!fresh && _last is { } last && last.Roots == key && last.Stamps.All(s => Stamp(s.Key) == s.Value))
        {
            Cetox.Core.Diagnostics.Diag.Info("duplicates", "nothing changed since the look: its result is used again");
            return last.Found;
        }
        _last = null;
        var start = shared?.Started ?? DateTime.UtcNow; // the files may have been listed for another place already
        var found = CleanupMeasurer.FindDuplicates(roots, minSize, folderMin, cancel, shared: shared);
        var stamps = new Dictionary<string, (long, DateTime)>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in found.Files.SelectMany(s => s.Paths).Concat(found.Folders.SelectMany(InFolders)))
        {
            cancel.ThrowIfCancellationRequested();
            // Changed while Cetox was reading: what was compared may not be what is there now, so nothing is kept.
            if (Stamp(path) is not { } stamp || stamp.Changed >= start) return found;
            stamps[path] = stamp;
        }
        _last = new Kept(key, found, stamps);
        return found;
    }

    /// <summary>Files of these sizes that the last look found copies of: another copy of a ticked file may stay there (DUP-11).</summary>
    public static IReadOnlyList<(string Path, long Size)> KnownOf(IReadOnlySet<long> sizes) =>
        _last is { } last ? last.Stamps.Where(s => sizes.Contains(s.Value.Size)).Select(s => (s.Key, s.Value.Size)).ToList() : [];

    /// <summary>Every file of every copy, and every folder on the way to it: a folder's time changes when something is
    /// added to it or taken away.</summary>
    private static IEnumerable<string> InFolders(CopiedFolderSet set)
    {
        foreach (var folder in set.Folders)
        {
            yield return folder;
            foreach (var rel in set.Files)
            {
                yield return Path.Join(folder, rel);
                for (var up = Path.GetDirectoryName(rel); !string.IsNullOrEmpty(up); up = Path.GetDirectoryName(up)) yield return Path.Join(folder, up);
            }
        }
    }

    private static (long Size, DateTime Changed)? Stamp(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.Exists) return (file.Length, FileActions.Changed(file.LastWriteTimeUtc, file.CreationTimeUtc));
            return Directory.Exists(path) ? (-1, Directory.GetLastWriteTimeUtc(path)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
