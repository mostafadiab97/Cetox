using Cetox.Core.Actions;
using Cetox.Core.Cleanup;

namespace Cetox.Windows;

/// <summary>
/// The user's own files that Cetox can offer one by one (FR-15, CHK-03): old downloads, big old files, duplicates (with the
/// copy that stays, Q45 A) and the files of folders left behind by uninstalled apps (Q46 A). Nothing here is ticked;
/// every file the user ticks becomes a <see cref="PlannedFile"/> with <see cref="PlannedFile.UserChose"/>. Files the guard
/// would refuse even then (OneDrive, system and Cetox folders) are never offered.
/// </summary>
public static class YourFilesPlanner
{
    /// <param name="Folders">Copied folders (inbox 49): one tick box per copy for all its files.</param>
    /// <param name="LimitReached">The duplicate search stopped at its reading limit; there may be more.</param>
    public sealed record Result(IReadOnlyList<PlannedFile> Files, IReadOnlyList<DuplicateGroup> Groups, IReadOnlyList<CopiedFolderGroup>? Folders = null, bool LimitReached = false)
    {
        public IReadOnlyList<CopiedFolderGroup> CopiedFolders => Folders ?? [];
    }

    public static bool Handles(CleanupLocation loc) => CleanupWays.YourFilesPlanned(loc);

    /// <summary>Documents, Pictures, Music, Videos: the copy of a duplicate found there stays by default (Q45 A).</summary>
    public static IReadOnlyList<string> MainFolders() => CleanupProbe.SandboxTokens is { } sandbox
        ? CleanupProbe.SandboxFolders(sandbox, "Documents", "Pictures", "Music", "Videos").ToList()
        : new[] { Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos }
            .Select(Environment.GetFolderPath).Where(p => p.Length > 0).ToList();

    private static string RootFor(IReadOnlyList<string> roots, string path) =>
        roots.Where(r => SafetyGuard.Inside(path, r)).OrderByDescending(r => r.Length).FirstOrDefault() ?? Path.GetDirectoryName(path)!;

    /// <summary>The big old files the review offers. Look counts the same list, so its total is what can be chosen: files
    /// in OneDrive are left out of both (they have their own line, with Windows' own way; second review).</summary>
    public static IReadOnlyList<PlannedFile> BigOld(CleanupLocation loc, IReadOnlyList<string> roots, DateTimeOffset now, SafetyGuard guard, CancellationToken cancel,
        SharedWalk? shared = null) =>
        CleanupMeasurer.BigOldFiles(roots, CleanupProbe.BigFileMin, CleanupProbe.BigFileUntouched, now, cancel, shared)
            .Select(f => new PlannedFile(f.Path, f.Size, f.Changed, loc.Id, RootFor(roots, f.Path), UserChose: true))
            .Where(f => guard.Refuse(f) is null).ToList();

    /// <summary>The old downloads the review offers; Look counts the same list (CHK-03). Files Windows hides as its own
    /// (desktop.ini, which gives the folder its icon) are no downloads.</summary>
    public static IReadOnlyList<PlannedFile> OldDownloads(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, SafetyGuard guard,
        CancellationToken cancel, SharedWalk walk, out int leftAlone)
    {
        const FileAttributes windowsOwn = FileAttributes.Hidden | FileAttributes.System;
        var old = loc.Paths.SelectMany(p => CleanupCatalog.Expand(p, tokens)).Where(CleanupProbe.Here) // moved to a network drive: left alone (LOK-09)
            .SelectMany(folder => walk.Under(folder, cancel)
                .Where(f => f.Changed <= (now - loc.OlderThan!.Value).UtcDateTime && (f.Attributes & windowsOwn) != windowsOwn)
                .Select(f => new PlannedFile(f.Path, f.Size, f.Changed, loc.Id, folder, UserChose: true))).ToList();
        var offered = old.Where(f => guard.Refuse(f) is null).OrderByDescending(f => f.Size).ToList();
        leftAlone = old.Count - offered.Count;
        return offered;
    }

    public static Result Plan(IEnumerable<CleanupLocation> places, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, SafetyGuard guard,
        CancellationToken cancel = default, IReadOnlyList<string>? userFolders = null, IReadOnlyCollection<string>? installed = null,
        IReadOnlyList<string>? mainFolders = null, long duplicatesFrom = CleanupProbe.DuplicateMin)
    {
        var roots = userFolders ?? CleanupProbe.UserFolders();
        var files = new List<PlannedFile>();
        var groups = new List<DuplicateGroup>();
        var folders = new List<CopiedFolderGroup>();
        var limit = false;
        string RootOf(string path) => RootFor(roots, path);
        void Offer(PlannedFile f)
        {
            if (guard.Refuse(f) is null) files.Add(f); // never offer what would be refused anyway
        }
        foreach (var loc in places.Where(Handles))
        {
            cancel.ThrowIfCancellationRequested();
            switch (loc.Scanner)
            {
                case CleanupCatalog.OldDownloads:
                    files.AddRange(OldDownloads(loc, tokens, now, guard, cancel, new SharedWalk(loc.Paths.SelectMany(p => CleanupCatalog.Expand(p, tokens))), out _));
                    break;
                case CleanupCatalog.BigOldFiles:
                    files.AddRange(BigOld(loc, roots, now, guard, cancel));
                    break;
                case CleanupCatalog.Duplicates:
                    var main = mainFolders ?? MainFolders();
                    var found = DuplicateCache.Find(roots, duplicatesFrom, CleanupProbe.CopiedFolderMin, fresh: false, cancel);
                    limit = found.LimitReached;
                    foreach (var set in found.Files)
                    {
                        var keeper = DuplicateRules.Keeper(set.Paths, Changed, main);
                        var all = set.Paths.Select(p => new PlannedFile(p, set.Size, Changed(p), loc.Id, RootOf(p), UserChose: true)).ToList();
                        // A group is shown when at least one copy may be removed, whichever copy the user keeps.
                        if (all.Count(f => guard.Refuse(f) is null) < 1 || all.Count < 2) continue;
                        files.AddRange(all.Where(f => f.Path != keeper && guard.Refuse(f) is null).Select(f => f with { KeepCopy = keeper }));
                        groups.Add(new DuplicateGroup(groups.Count + 1, set.Size, set.Paths, all.First(f => f.Path == keeper), all));
                    }
                    foreach (var set in found.Folders)
                    {
                        // Every file of every copy as found; the copy that stays by the same rule as single files (the one
                        // in the main folders, otherwise the one changed longest ago).
                        var filesOf = set.Folders.ToDictionary(f => f, f => (IReadOnlyList<PlannedFile>)set.Files
                            .Select((rel, i) => new PlannedFile(Path.Join(f, rel), set.Sizes[i], Changed(Path.Join(f, rel)), loc.Id, RootOf(f), UserChose: true)).ToList(),
                            StringComparer.OrdinalIgnoreCase);
                        var keeper = DuplicateRules.Keeper(set.Folders, f => filesOf[f].Max(x => x.ChangedUtc), main);
                        // Negative ids: never the same as a group of single files, however many there are.
                        var group = new CopiedFolderGroup(-(folders.Count + 1), set.Size, set.Folders, set.Files, filesOf, keeper);
                        var choice = new FolderChoice(group, guard.Refuse, guard.RefuseFolder);
                        if (!set.Folders.Any(f => choice.WhyNot(f) is null)) continue; // no copy could ever go
                        folders.Add(group);
                        files.AddRange(set.Folders.Where(choice.CanTick).SelectMany(choice.Offer));
                    }
                    break;
                case CleanupCatalog.Leftovers:
                    foreach (var (folder, _) in CleanupMeasurer.Leftovers(CleanupProbe.AppDataHere(tokens), installed ?? CleanupProbe.ProgramsStillThere(),
                                 CleanupProbe.LeftoverMin, CleanupProbe.LeftoverUntouched, now, cancel, ProgramLeftovers.UsedPaths()))
                        CleanupMeasurer.Walk(folder, null, null, cancel, (p, s, t) => Offer(new PlannedFile(p, s, t, loc.Id, folder, UserChose: true)));
                    break;
            }
        }
        Cetox.Core.Diagnostics.Diag.Info("review", $"your files: {files.Count:N0} offered, {groups.Count} duplicate groups, {folders.Count} copied folders"
            + (folders.Count > 0 ? " (" + string.Join("; ", folders.Select(g => $"{g.Folders.Count} copies of {g.Files.Count:N0} files, keeps {Cetox.Core.Diagnostics.Diag.P(g.Keeper)}")) + ")" : ""));
        return new Result(files, groups, folders, limit);
    }

    private static DateTime Changed(string path)
    {
        // The same rule as everywhere else: the later of written and created (a copy made today keeps an old write
        // time); FileActions compares exactly this (review 0.9, 1).
        try { return FileActions.Changed(File.GetLastWriteTimeUtc(path), File.GetCreationTimeUtc(path)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return DateTime.MaxValue; }
    }
}
