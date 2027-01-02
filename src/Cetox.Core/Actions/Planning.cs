using Cetox.Core.Cleanup;

namespace Cetox.Core.Actions;

/// <summary>
/// Builds the review list: every file of the ticked places that would be touched, found the same way the Look measured
/// them (links and junctions not followed, cloud-only files skipped, age and name filters). Only places marked Safe or
/// "Check first" can be planned (Q34 A, D-040, D-081): anything else is refused, so a wrong tick box can never reach the runner.
/// </summary>
public static class PlanBuilder
{
    public static IReadOnlyList<PlannedFile> Files(IEnumerable<CleanupLocation> ticked, IReadOnlyDictionary<string, string> tokens,
        DateTimeOffset now, CancellationToken cancel = default, IReadOnlyCollection<string>? running = null,
        Func<string, bool>? elsewhere = null)
    {
        var list = new List<PlannedFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var loc in ticked)
        {
            if (!CanPlan(loc)) throw new ArgumentException($"Place '{loc.Id}' cannot be cleaned in this version.", nameof(ticked));
            foreach (var pattern in loc.Paths)
                foreach (var folder in CleanupCatalog.Expand(pattern, tokens))
                {
                    if (elsewhere?.Invoke(folder) == true) continue; // as when measured (review D-17)
                    if (File.Exists(folder)) continue; // Safe places are folders; a single named file is never planned
                    CleanupMeasurer.Walk(folder, loc.FilePattern, loc.OlderThan is { } age ? now - age : null, cancel,
                        (path, size, changed) => { if (seen.Add(path)) list.Add(new PlannedFile(path, size, changed, loc.Id, folder)); },
                        skipSubfolder: CleanupMeasurer.QuietRule(loc, now, running)); // the same rule as the measuring
                }
        }
        return list;
    }

    /// <summary>The Safe places' files and the ticked ones as one list. One entry per file; a duplicate's entry (naming the
    /// copy that stays) wins over the same file ticked as a big old file, so the "one copy stays" check always sees it
    /// (review 0.10, 11).</summary>
    public static IReadOnlyList<PlannedFile> Together(IEnumerable<PlannedFile> safe, IEnumerable<PlannedFile> ticked) =>
        safe.Concat(ticked.OrderBy(f => f.KeepCopy is null ? 1 : 0)).DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Places cleaned as a whole: Safe and "Check first" ones with plain folders (CHK-01; no special reader such as
    /// the Recycle Bin, and never the user's own files).</summary>
    public static bool CanPlan(CleanupLocation loc) => loc.Risk is CleanupRisk.Safe or CleanupRisk.CheckFirst && loc.Scanner is null;
}

/// <summary>A drive as the way chooser sees it.</summary>
/// <param name="Name">"D:"</param>
/// <param name="Fixed">A fixed disk (not removable, network, optical or RAM disk).</param>
/// <param name="CanHold">Cetox may create its holding folder at the drive's root.</param>
/// <param name="Encrypted">BitLocker protection as Windows shows it: true on, false off, null not known.</param>
public sealed record DriveSpace(string Name, bool Fixed, bool Ready, long Free, bool CanHold, bool? Encrypted = null);

public enum PreselectWhy
{
    /// <summary>A fixed drive other than the Windows drive has room: the holding area there (Q35 A).</summary>
    HoldingArea,
    /// <summary>No other fixed drive: the Recycle Bin, and the screen says why.</summary>
    NoOtherDrive,
    /// <summary>Other fixed drives, but none with room for the batch and the margin: the Recycle Bin, and why.</summary>
    OtherDrivesFull,
    /// <summary>The Windows drive has no room for the list of so many files: the Recycle Bin when it fits, and why (WAY-09).</summary>
    ListNoRoom,
    /// <summary>Neither the holding area nor the Recycle Bin can take the batch: nothing is pre-selected (Q39 A, D-044).</summary>
    NothingFits,
    /// <summary>Your own files from an encrypted drive, and the holding drive is not encrypted: the Recycle Bin (on the
    /// files' own drive), and the screen says why (D-060, review D-04).</summary>
    EncryptedSource,
}

public sealed record Preselection(RemoveWay? Way, string? HoldingDrive, PreselectWhy Why);

public enum EncryptionNotice { None, TemporaryFiles, YourFiles }

/// <summary>A drive's Recycle Bin: its size and what is in it already (read once per review).</summary>
public sealed record BinRoom(long Capacity, long Used)
{
    /// <summary>Fits without Windows throwing anything away: next to what is in it, and no single file larger than the bin.</summary>
    public bool Fits(long batchBytes, long largestFile) => Capacity > 0 && largestFile <= Capacity && Used + batchBytes <= Capacity;
}

/// <summary>Whether everything handed to the Recycle Bin arrived there (NEV-05).</summary>
public static class BinCount
{
    /// <summary>How many fewer items the bins gained than files were handed to them; 0 when all arrived, or when a bin
    /// cannot be counted any more.</summary>
    /// <param name="before">Items in each drive's bin before the batch.</param>
    /// <param name="now">Items in a drive's bin now; null when Windows does not say.</param>
    public static int Shortfall(IReadOnlyDictionary<string, long> before, Func<string, long?> now, int handed)
    {
        long gained = 0;
        foreach (var (drive, count) in before)
        {
            if (now(drive) is not { } items) return 0;
            gained += items - count;
        }
        return (int)Math.Max(0, handed - gained);
    }
}

/// <summary>Which ways can take the files that are ticked now, and which one would be pre-selected.</summary>
public sealed record WayJudgement(IReadOnlyList<string> HoldDrives, bool RecycleFits, Preselection Preselect)
{
    /// <summary>The way Cetox pre-selects while the user has not picked one: D-060 first (an encrypted source: the Recycle
    /// Bin), then a remembered choice that fits, then the recommended way; never "Delete permanently".</summary>
    /// <param name="remembered">"holding" or "recycle" (settings), or null.</param>
    public RemoveWay? Way(string? remembered) => Preselect.Why == PreselectWhy.EncryptedSource ? RemoveWay.RecycleBin : remembered switch
    {
        "holding" when HoldDrives.Count > 0 => RemoveWay.HoldingArea,
        "recycle" when RecycleFits => RemoveWay.RecycleBin,
        _ => Preselect.Way,
    };

    /// <summary>The holding drive offered now: the user's own choice while it still fits, else the recommended one.</summary>
    public string? HoldDrive(string? chosen, bool userChose)
    {
        var fits = chosen is not null && HoldDrives.Contains(chosen);
        return fits && userChose ? chosen : Preselect.HoldingDrive ?? (fits ? chosen : HoldDrives.Count > 0 ? HoldDrives[0] : null);
    }
}

/// <summary>Which way is pre-selected on the review sheet (D-040 Q35 A, D-044 Q39 A). Permanent is never pre-selected.</summary>
public static class WayChooser
{
    /// <summary>Lists up to this size are written with Cetox's own reserve even on a full drive (review D-05).</summary>
    private const long ListsAlwaysFit = 4L << 20;

    /// <summary>Kept free on the holding drive after the batch, so that drive stays usable.</summary>
    public const long Margin = 1L << 30;

    /// <summary>
    /// Review D-01 (inbox 64): the ways are judged on the files that are planned now (the Safe places and what is
    /// ticked), again at every tick, not on everything the review offers; otherwise one large unticked file could
    /// leave "Delete permanently" as the only way. <paramref name="bins"/>: each drive's Recycle Bin (key "C:"), null
    /// when it is switched off or cannot be read (then it does not fit).
    /// </summary>
    public static WayJudgement Judge(IReadOnlyList<DriveSpace> drives, string windowsDrive, IReadOnlyList<PlannedFile> planned,
        IReadOnlyDictionary<string, BinRoom?> bins)
    {
        var bytes = planned.Sum(f => f.Size);
        var recycleFits = planned.GroupBy(f => f.Path[..2].ToUpperInvariant())
            .All(g => bins.TryGetValue(g.Key, out var bin) && bin is not null && bin.Fits(g.Sum(f => f.Size), g.Max(f => f.Size)));
        // The list of so many files lies on the Windows drive: without room for it a holding cleaning could not begin (WAY-09).
        var windows = drives.FirstOrDefault(d => string.Equals(d.Name.TrimEnd('\\'), windowsDrive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
        // Counted exactly only when the most it can be does not fit: this runs at every tick.
        if (windows is { Ready: true } && windows.Free < HoldingParts.OwnRoomAtMost(planned)
            && HoldingParts.OwnRoom(planned) is var own && own > ListsAlwaysFit && windows.Free < own)
            return new WayJudgement([], recycleFits, new(recycleFits ? RemoveWay.RecycleBin : null, null, PreselectWhy.ListNoRoom));
        var hold = drives.Where(d => d.Fixed && d.Ready && d.CanHold && d.Free - bytes >= Margin).OrderByDescending(d => d.Free)
            .Select(d => d.Name).ToList();
        return new WayJudgement(hold, recycleFits, Preselect(drives, windowsDrive, bytes, recycleFits, planned));
    }

    /// <summary>The fixed drive other than the Windows drive with the most free space that keeps the margin, or null.</summary>
    public static string? HoldingDrive(IEnumerable<DriveSpace> drives, string windowsDrive, long batchBytes) =>
        Candidates(drives, windowsDrive).Where(d => d.Free - batchBytes >= Margin).OrderByDescending(d => d.Free)
            .Select(d => d.Name).FirstOrDefault();

    public static Preselection Preselect(IEnumerable<DriveSpace> drives, string windowsDrive, long batchBytes, bool recycleBinFits,
        IEnumerable<PlannedFile>? files = null)
    {
        var list = drives.ToList();
        if (HoldingDrive(list, windowsDrive, batchBytes) is { } drive)
            return recycleBinFits && files is not null && LeavesEncryption(list, files, drive)
                ? new(RemoveWay.RecycleBin, drive, PreselectWhy.EncryptedSource)
                : new(RemoveWay.HoldingArea, drive, PreselectWhy.HoldingArea);
        if (!recycleBinFits) return new(null, null, PreselectWhy.NothingFits);
        return new(RemoveWay.RecycleBin, null, Candidates(list, windowsDrive).Any() ? PreselectWhy.OtherDrivesFull : PreselectWhy.NoOtherDrive);
    }

    /// <summary>
    /// D-060 (review D-04): would the holding area put the user's own files from a drive known to be encrypted onto a
    /// drive known not to be? Held copies do not keep encryption. Caches and temporary files do not count; a drive
    /// whose state is not known never raises the warning.
    /// </summary>
    public static bool LeavesEncryption(IEnumerable<DriveSpace> drives, IEnumerable<PlannedFile> files, string holdingDrive)
    {
        var list = drives.ToList();
        bool? Encrypted(string name) => list.FirstOrDefault(d => string.Equals(d.Name.TrimEnd('\\'), name.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))?.Encrypted;
        if (Encrypted(holdingDrive) != false) return false;
        return files.Where(f => f.UserChose && f.Path.Length >= 2).Select(f => f.Path[..2]).Distinct(StringComparer.OrdinalIgnoreCase)
            .Any(source => Encrypted(source) == true);
    }

    /// <summary>D-068 (Q63 A): what an unencrypted holding drive means for this batch: the user's own files (the Recycle
    /// Bin is pre-selected, D-060), only temporary files and caches (the holding area stays selected), or nothing.</summary>
    public static EncryptionNotice Encryption(IEnumerable<DriveSpace> drives, IEnumerable<PlannedFile> files, string holdingDrive)
    {
        var list = files.ToList();
        var all = drives.ToList();
        if (LeavesEncryption(all, list, holdingDrive)) return EncryptionNotice.YourFiles;
        return LeavesEncryption(all, list.Select(f => f with { UserChose = true }), holdingDrive) ? EncryptionNotice.TemporaryFiles : EncryptionNotice.None;
    }

    private static IEnumerable<DriveSpace> Candidates(IEnumerable<DriveSpace> drives, string windowsDrive) =>
        drives.Where(d => d.Fixed && d.Ready && d.CanHold && !string.Equals(d.Name.TrimEnd('\\'), windowsDrive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
}

/// <summary>A batch kept in the holding area.</summary>
public sealed record HeldBatch(string Id, string Drive, DateTimeOffset Made, long Bytes, int Files, int? KeepDays = null);

/// <summary>Batches are kept 7 days; when Cetox opens it lists the older ones and removes them only after one click
/// (Q36 A, D-040). Nothing is removed without that click, and the click removes exactly the listed batches.</summary>
public static class HoldingExpiry
{
    public const int DefaultDays = 7;
    public const int MinDays = 1, MaxDays = 90;

    public static int Days(int? setting) => setting is { } d && d >= MinDays && d <= MaxDays ? d : DefaultDays;

    /// <summary>A batch is due after the user's days, or after its own longer minimum (leftovers: 30, Q46 A).</summary>
    public static IReadOnlyList<HeldBatch> Expired(IEnumerable<HeldBatch> batches, DateTimeOffset now, int days) =>
        batches.Where(b => now - b.Made >= TimeSpan.FromDays(Math.Max(days, b.KeepDays ?? 0))).OrderBy(b => b.Made).ToList();

    /// <summary>Whole days until the batch is due, a begun day counted; 0 when it is due.</summary>
    public static int DaysLeft(HeldBatch batch, DateTimeOffset now, int days) =>
        Math.Max(0, (int)Math.Ceiling((TimeSpan.FromDays(Math.Max(days, batch.KeepDays ?? 0)) - (now - batch.Made)).TotalDays));
}

/// <summary>A set of identical files: every copy, and the one that stays (the user can choose another).</summary>
/// <param name="KeeperFile">The copy that stays, as it was found (its own size and time), so it can be offered after
/// "Keep this one" moves the role to another copy; never offered while it stays.</param>
/// <param name="Files">Every copy as found (also those Cetox may never touch, so the review can say why).</param>
public sealed record DuplicateGroup(int Id, long Size, IReadOnlyList<string> Copies, PlannedFile KeeperFile, IReadOnlyList<PlannedFile>? Files = null)
{
    public string Keeper => KeeperFile.Path;
}

/// <summary>Duplicates (FR-15, Q45 A, D-052): which copy stays, and the rule that one always does.</summary>
/// <summary>
/// One group of identical files as the review shows it (FR-15, Q45 A): exactly one copy stays; every other copy that
/// Cetox may touch is offered with its own tick box, none ticked; a copy Cetox may never touch (for example in
/// OneDrive) says why and has no tick box. "Keep this one" moves the role of the copy that stays to any copy.
/// </summary>
public sealed class DuplicateChoice
{
    private readonly Dictionary<string, PlannedFile> _copies;
    private readonly Dictionary<string, string?> _whyNot;

    /// <param name="refuse">The safety guard's answer for a copy (null: it may be removed when ticked).</param>
    public DuplicateChoice(DuplicateGroup group, IEnumerable<PlannedFile> offered, Func<PlannedFile, string?> refuse)
    {
        Group = group;
        _copies = new(StringComparer.OrdinalIgnoreCase) { [group.Keeper] = group.KeeperFile with { KeepCopy = null } };
        foreach (var f in (group.Files ?? []).Concat(offered).Where(f => group.Copies.Contains(f.Path, StringComparer.OrdinalIgnoreCase)))
            _copies.TryAdd(f.Path, f with { KeepCopy = null });
        _whyNot = _copies.ToDictionary(c => c.Key, c => refuse(c.Value with { KeepCopy = Other(c.Key) }), StringComparer.OrdinalIgnoreCase);
        Keeper = group.Keeper;
    }

    public DuplicateGroup Group { get; }

    /// <summary>The copy that stays now.</summary>
    public string Keeper { get; private set; }

    /// <summary>The copies listed (the one that stays first in the group's order).</summary>
    public IReadOnlyList<string> Copies => _copies.Keys.ToList();

    /// <summary>Why a copy can never be removed, or null.</summary>
    public string? WhyNot(string path) => _whyNot.GetValueOrDefault(path);

    /// <summary>A tick box for this copy: it is not the one that stays, and Cetox may remove it.</summary>
    public bool CanTick(string path) => !string.Equals(path, Keeper, StringComparison.OrdinalIgnoreCase) && _copies.ContainsKey(path) && WhyNot(path) is null;

    /// <summary>The file a tick on this copy puts in the plan (naming the copy that stays), or null.</summary>
    public PlannedFile? Offer(string path) => CanTick(path) ? _copies[path] with { KeepCopy = Keeper } : null;

    /// <summary>"Keep this one": this copy stays instead. False for a path that is not in the group.</summary>
    public bool Keep(string path)
    {
        if (!_copies.ContainsKey(path)) return false;
        Keeper = _copies.Keys.First(k => string.Equals(k, path, StringComparison.OrdinalIgnoreCase));
        return true;
    }

    private string Other(string path) => _copies.Keys.FirstOrDefault(k => !string.Equals(k, path, StringComparison.OrdinalIgnoreCase)) ?? path;
}

/// <summary>A copied folder as the review offers it (inbox 49): every copy with its files as found, and the copy that
/// stays. <see cref="Files"/> are relative to each copy.</summary>
public sealed record CopiedFolderGroup(int Id, long Size, IReadOnlyList<string> Folders, IReadOnlyList<string> Files,
    IReadOnlyDictionary<string, IReadOnlyList<PlannedFile>> FilesOf, string Keeper);

/// <summary>
/// One copied folder in the review (inbox 49): exactly one copy stays; each other copy gets one tick box that puts all
/// its files in the plan, each naming its own twin in the copy that stays, so every file is checked against its twin
/// just before it goes. A copy the safety guard would refuse (for example in OneDrive, or one of the user's main
/// folders itself) says why and has no tick box. "Keep this one" works on every copy.
/// </summary>
public sealed class FolderChoice
{
    private readonly Dictionary<string, string?> _whyNot;

    /// <param name="refuse">The guard's answer for one file.</param>
    /// <param name="refuseFolder">The guard's answer for the folder itself (removed at the end when empty).</param>
    public FolderChoice(CopiedFolderGroup group, Func<PlannedFile, string?> refuse, Func<PlannedFile, string?> refuseFolder)
    {
        Group = group;
        Keeper = group.Keeper;
        _whyNot = new(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in group.Folders)
        {
            var files = group.FilesOf[folder];
            var first = files[0];
            _whyNot[folder] = refuseFolder(first with { Path = folder, Size = 0 })
                ?? files.Select(f => refuse(f with { KeepCopy = Twin(Other(folder), folder, f.Path) })).FirstOrDefault(w => w is not null);
        }
    }

    public CopiedFolderGroup Group { get; }

    public string Keeper { get; private set; }

    public IReadOnlyList<string> Folders => Group.Folders;

    public string? WhyNot(string folder) => _whyNot.GetValueOrDefault(folder);

    public bool CanTick(string folder) => !string.Equals(folder, Keeper, StringComparison.OrdinalIgnoreCase) && _whyNot.ContainsKey(folder) && WhyNot(folder) is null;

    /// <summary>The files a tick on this copy puts in the plan, each naming its twin in the copy that stays; empty when
    /// the copy cannot be ticked.</summary>
    public IReadOnlyList<PlannedFile> Offer(string folder) => !CanTick(folder) ? [] :
        Group.FilesOf[Group.Folders.First(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase))]
            .Select(f => f with { KeepCopy = Twin(Keeper, folder, f.Path), CopyFolder = folder, UserChose = true }).ToList();

    public bool Keep(string folder)
    {
        var found = Group.Folders.FirstOrDefault(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
        if (found is null) return false;
        Keeper = found;
        return true;
    }

    /// <summary>The same file in another copy: "X\Trip\a\b.jpg" in "Y\Trip" is "Y\Trip\a\b.jpg".</summary>
    public static string Twin(string otherFolder, string folder, string path) => otherFolder + path[folder.Length..];

    private string Other(string folder) => Group.Folders.FirstOrDefault(f => !string.Equals(f, folder, StringComparison.OrdinalIgnoreCase)) ?? folder;
}

public static class DuplicateRules
{
    /// <summary>The copy that stays by default: one in the user's main folders (Documents, Pictures, Music, Videos),
    /// otherwise the oldest; the oldest among several such, then the shortest path. The user can choose another.</summary>
    public static string Keeper(IReadOnlyList<string> copies, Func<string, DateTime> changedUtc, IReadOnlyCollection<string> mainFolders)
    {
        if (copies.Count == 0) throw new ArgumentException("A duplicate set has copies.", nameof(copies));
        var inMain = copies.Where(c => mainFolders.Any(m => SafetyGuard.Inside(c, m))).ToList();
        return (inMain.Count > 0 ? inMain : copies)
            .OrderBy(changedUtc).ThenBy(c => c.Length).ThenBy(c => c, StringComparer.OrdinalIgnoreCase).First();
    }

    /// <summary>Whether a plan would remove a copy that another planned file names as the one that stays.</summary>
    public static bool RemovesAKeptCopy(IEnumerable<PlannedFile> files)
    {
        var list = files.ToList();
        var removed = list.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return list.Any(f => f.KeepCopy is { } k && removed.Contains(k));
    }
}
