using Cetox.Core.Actions;
using Cetox.Core.Cleanup;

namespace Cetox.Windows;

/// <summary>
/// The user's own files that Cetox can offer one by one (FR-15, 0.7 part of 0.9.0): big old files, duplicates (with the
/// copy that stays, Q45 A) and the files of folders left behind by uninstalled apps (Q46 A). Nothing here is ticked;
/// every file the user ticks becomes a <see cref="PlannedFile"/> with <see cref="PlannedFile.UserChose"/>. Files the guard
/// would refuse even then (OneDrive, system and Cetox folders) are never offered.
/// </summary>
public static class YourFilesPlanner
{
    public sealed record Result(IReadOnlyList<PlannedFile> Files, IReadOnlyList<DuplicateGroup> Groups);

    public static bool Handles(CleanupLocation loc) =>
        loc.Scanner is CleanupCatalog.BigOldFiles or CleanupCatalog.Duplicates or CleanupCatalog.Leftovers;

    /// <summary>Documents, Pictures, Music, Videos: the copy of a duplicate found there stays by default (Q45 A).</summary>
    public static IReadOnlyList<string> MainFolders() => CleanupProbe.SandboxTokens is { } sandbox
        ? CleanupProbe.SandboxFolders(sandbox, "Documents", "Pictures", "Music", "Videos").ToList()
        : new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }
            .Select(Environment.GetFolderPath).Where(p => p.Length > 0).ToList();

    public static Result Plan(IEnumerable<CleanupLocation> places, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, SafetyGuard guard,
        CancellationToken cancel = default, IReadOnlyList<string>? userFolders = null, IReadOnlyCollection<string>? installed = null,
        IReadOnlyList<string>? mainFolders = null)
    {
        var roots = userFolders ?? CleanupProbe.UserFolders();
        var files = new List<PlannedFile>();
        var groups = new List<DuplicateGroup>();
        string RootOf(string path) => roots.Where(r => SafetyGuard.Inside(path, r)).OrderByDescending(r => r.Length).FirstOrDefault() ?? Path.GetDirectoryName(path)!;
        void Offer(PlannedFile f)
        {
            if (guard.Refuse(f) is null) files.Add(f); // never offer what would be refused anyway
        }
        foreach (var loc in places.Where(Handles))
        {
            cancel.ThrowIfCancellationRequested();
            switch (loc.Scanner)
            {
                case CleanupCatalog.BigOldFiles:
                    foreach (var (path, size, changed) in CleanupMeasurer.BigOldFiles(roots, CleanupProbe.BigFileMin, CleanupProbe.BigFileUntouched, now, cancel))
                        Offer(new PlannedFile(path, size, changed, loc.Id, RootOf(path), UserChose: true));
                    break;
                case CleanupCatalog.Duplicates:
                    var main = mainFolders ?? MainFolders();
                    foreach (var set in CleanupMeasurer.Duplicates(roots, CleanupProbe.DuplicateMin, cancel))
                    {
                        var keeper = DuplicateRules.Keeper(set.Paths, Changed, main);
                        var all = set.Paths.Select(p => new PlannedFile(p, set.Size, Changed(p), loc.Id, RootOf(p), UserChose: true)).ToList();
                        // A group is shown when at least one copy may be removed, whichever copy the user keeps.
                        if (all.Count(f => guard.Refuse(f) is null) < 1 || all.Count < 2) continue;
                        files.AddRange(all.Where(f => f.Path != keeper && guard.Refuse(f) is null).Select(f => f with { KeepCopy = keeper }));
                        groups.Add(new DuplicateGroup(groups.Count + 1, set.Size, set.Paths, all.First(f => f.Path == keeper), all));
                    }
                    break;
                case CleanupCatalog.Leftovers:
                    foreach (var (folder, _) in CleanupMeasurer.Leftovers([tokens["AppData"], tokens["LocalAppData"]], installed ?? CleanupProbe.InstalledNames(),
                                 CleanupProbe.LeftoverMin, CleanupProbe.LeftoverUntouched, now, cancel))
                        CleanupMeasurer.Walk(folder, null, null, cancel, (p, s, t) => Offer(new PlannedFile(p, s, t, loc.Id, folder, UserChose: true)));
                    break;
            }
        }
        return new Result(files, groups);
    }

    private static DateTime Changed(string path)
    {
        // The same rule as everywhere else: the later of written and created (a copy made today keeps an old write
        // time); FileActions compares exactly this (review 0.9, 1).
        try { return FileActions.Changed(File.GetLastWriteTimeUtc(path), File.GetCreationTimeUtc(path)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return DateTime.MaxValue; }
    }
}
