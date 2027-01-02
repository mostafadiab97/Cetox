using Cetox.Core.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Cetox.Core.Actions;

namespace Cetox.Windows;

/// <summary>
/// The holding area (Q35 A, Q36 A, review 0.5 B1/B2):
/// <list type="bullet">
/// <item>Held files lie in "X:\Cetox Holding\&lt;account&gt;\&lt;batch&gt;\files\…" on a fixed, non-USB NTFS drive other
/// than the Windows drive. The account folder is made with its own permissions: only this Windows account, the system
/// and administrators can open it. Before every use Cetox checks that it is not a link and is owned by this account
/// (or by the administrators or the system), so another account cannot plant or read anything there.</item>
/// <item>Cetox's own list of each batch, with a fingerprint (SHA-256) of every held file, is kept in the user's private
/// app folder (%LOCALAPPDATA%\Cetox\holding). That list is the one Cetox works from. The "manifest.json" next to the
/// held files is a copy of it (D-061, review R-01): read only by <see cref="FindAgain"/> when a batch has no list here
/// (Cetox was uninstalled and installed again), and then only after checks that catch a damaged or stale copy. The copy
/// lies in the user's own folder, so a program running as the user could change it, as it could change the user's own
/// files; restoring from it still never overwrites a file and never runs with more than the user's rights. Held places
/// are always worked out again from the batch folder and the original path; a file is put back only if its
/// fingerprint matches.</item>
/// <item>Restoring moves each file back with the same copy-check-delete as holding; removing deletes Cetox's own held
/// copies. Both write their log line first and do nothing without it. Nothing here runs without the user's click,
/// except setting things right after a crash at start.</item>
/// </list>
/// </summary>
public sealed class HoldingStore
{
    private readonly IActionLog _log;
    private readonly string _index;
    private readonly string _sid;
    private readonly Func<DateTimeOffset> _clock;
    private readonly Func<IEnumerable<string>> _holdDrives;

    /// <param name="indexFolder">Where Cetox keeps its own lists (private to the user).</param>
    /// <param name="sid">The Windows account (security id) whose holding folders are used.</param>
    /// <param name="holdDrives">Drives where a batch is looked for when its drive letter changed (fixed, not USB).</param>
    public HoldingStore(IActionLog log, string indexFolder, string? sid = null, Func<DateTimeOffset>? clock = null, Func<IEnumerable<string>>? holdDrives = null)
    {
        _log = log;
        _index = indexFolder;
        _sid = sid ?? CurrentSid();
        _clock = clock ?? (() => DateTimeOffset.Now);
        _holdDrives = holdDrives ?? FixedDrives;
    }

    public static HoldingStore ForCurrentUser(IActionLog log) =>
        new(log, Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "holding"));

    public static string CurrentSid()
    {
        using var me = WindowsIdentity.GetCurrent();
        return me.User?.Value ?? throw new InvalidOperationException("Windows did not give this account's security id.");
    }

    /// <summary>"X:\Cetox Holding": shared by the accounts of this PC, holds one folder per account.</summary>
    public static string SharedRoot(string drive) => Path.Join(drive.TrimEnd('\\') + "\\", FileActions.HoldingFolderName);

    public static string UserRoot(string drive, string sid) => Path.Join(SharedRoot(drive), sid);

    public static string BatchFolder(string drive, string sid, string batchId) => Path.Join(UserRoot(drive, sid), batchId);

    private string Folder(string drive, string batchId) => BatchFolder(drive, _sid, batchId);

    private string IndexPath(string batchId) => Path.Join(_index, batchId + ".json");

    private const string Administrators = "S-1-5-32-544", LocalSystem = "S-1-5-18";

    /// <summary>
    /// Null when this account's holding folder on <paramref name="drive"/> is safe to use (made now if
    /// <paramref name="create"/>), otherwise why not: the drive is not NTFS (no permissions), a folder on the way is a
    /// link, or the account folder belongs to someone else.
    /// </summary>
    public static string? Check(string drive, string sid, bool create) => Check(drive, sid, create, out _, out _);

    private static string? Check(string drive, string sid, bool create, out bool madeShared, out bool madeMine)
    {
        madeShared = madeMine = false;
        try
        {
            if (!string.Equals(new DriveInfo(drive.TrimEnd('\\') + "\\").DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase))
                return "the drive does not keep file permissions (not NTFS)";
            var shared = SharedRoot(drive);
            if (!Exists(shared))
            {
                if (!create) return "no holding folder";
                Directory.CreateDirectory(shared);
                madeShared = true;
            }
            if (IsLink(shared)) return "the holding folder is a link";
            var mine = UserRoot(drive, sid);
            if (!Exists(mine))
            {
                if (!create) return "no holding folder for this account";
                MakePrivate(mine, sid);
                madeMine = true;
            }
            if (IsLink(mine)) return "the account's holding folder is a link";
            var acl = new DirectoryInfo(mine).GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
            var owner = acl.GetOwner(typeof(SecurityIdentifier))?.Value;
            if (owner != sid && owner != Administrators && owner != LocalSystem) return "the account's holding folder belongs to someone else";
            if (!acl.AreAccessRulesProtected) return "the account's holding folder takes its permissions from the drive";
            foreach (FileSystemAccessRule rule in acl.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Allow && rule.IdentityReference.Value != sid
                    && rule.IdentityReference.Value != Administrators && rule.IdentityReference.Value != LocalSystem)
                    return "the account's holding folder is open to other accounts";
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or IdentityNotMappedException)
        {
            return ex.Message;
        }
    }

    /// <summary>The account folder: owned by the account, its permissions not inherited from the drive, open only to
    /// the account, the system and administrators (and so for everything made inside it).</summary>
    private static void MakePrivate(string folder, string sid)
    {
        DirectorySecurity Security(bool withOwner)
        {
            var security = new DirectorySecurity();
            if (withOwner) security.SetOwner(new SecurityIdentifier(sid));
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            foreach (var who in new[] { sid, LocalSystem, Administrators })
                security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(who), FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            return security;
        }
        try { Security(withOwner: true).CreateDirectory(folder); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or PrivilegeNotHeldException)
        {
            if (Exists(folder)) throw;
            Security(withOwner: false).CreateDirectory(folder); // Windows sets the owner (the account, or the administrators)
        }
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path) || IsLink(path);

    /// <summary>The attributes of the entry itself (a link is not followed).</summary>
    private static bool IsLink(string path)
    {
        try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Whether Cetox may keep this account's files on this drive. Folders made only to check are removed again.</summary>
    public static bool CanHold(string drive, string? sid = null)
    {
        sid ??= CurrentSid();
        var problem = Check(drive, sid, create: true, out var madeShared, out var madeMine);
        try
        {
            if (problem is not null) return false;
            var probe = Path.Join(UserRoot(drive, sid), ".cetox-probe-" + Guid.NewGuid().ToString("N")[..8]);
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            if (madeMine) try { Directory.Delete(UserRoot(drive, sid)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            if (madeShared) try { Directory.Delete(SharedRoot(drive)); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Keeps this account's holding folder on <paramref name="drive"/> open while a batch runs, without allowing it to be
    /// renamed or deleted, then checks it again: nobody can swap it for a link in the middle of the batch (second review
    /// 0.5, finding 3). Null when it cannot be pinned or is not safe to use.
    /// </summary>
    public IDisposable? Pin(string drive)
    {
        var folder = UserRoot(drive, _sid);
        var handle = CreateFileW(folder, ListDirectory, ShareRead | ShareWrite, IntPtr.Zero, OpenExisting, BackupSemantics | OpenReparsePoint, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            handle.Dispose();
            return null;
        }
        if (Check(drive, _sid, create: false) is not null || !FileActions.SamePlace(handle, folder))
        {
            handle.Dispose();
            return null;
        }
        return handle;
    }

    private const uint ListDirectory = 0x1, ShareRead = 0x1, ShareWrite = 0x2, OpenExisting = 3, BackupSemantics = 0x02000000, OpenReparsePoint = 0x00200000;

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    /// <summary>What the cleaning page calls before a holding batch: <see cref="Begin"/>, then the account's folder
    /// pinned for the whole batch (dispose after <see cref="Finish"/>). Null: do not start (nothing was moved).</summary>
    public IDisposable? Start(CleanupPlan plan)
    {
        if (plan.HoldingDrive is not { } drive || !Begin(plan)) return null;
        if (Pin(drive) is { } pin) return pin;
        Drop(drive.TrimEnd('\\').ToUpperInvariant(), plan.Id);
        return null;
    }

    /// <summary>The size of one list of a large cleaning (tests take a small one).</summary>
    public int PartBytes { get; init; } = HoldingParts.PartBytes;

    /// <summary>
    /// Runs a confirmed holding cleaning of any size from beginning to end (HLD-12). Null: nothing was started and nothing was
    /// moved; <see cref="ListNotWritten"/> says whether this PC's own drive was the reason.
    /// </summary>
    public BatchResult? Run(CleanupPlan plan, ActionRunner runner, CancellationToken stop = default, IProgress<int>? progress = null)
    {
        if (!plan.Confirmed) throw new InvalidOperationException("A batch runs only after the user confirmed it on the review sheet.");
        if (DuplicateRules.RemovesAKeptCopy(plan.Files)) // asked of the whole plan: the copy that stays may be in another part
            throw new InvalidOperationException("A plan may never remove a copy that is meant to stay (Q45 A).");
        ListNotWritten = false;
        ListSaved = true;
        if (plan.HoldingDrive is not { } given || Check(given, _sid, create: true) is not null) return null;
        var drive = given.TrimEnd('\\').ToUpperInvariant();
        var parts = HoldingParts.Split(plan, Path.Join(Folder(drive, plan.Id), "files"), id => File.Exists(IndexPath(id)) || Directory.Exists(Folder(drive, id)), PartBytes);
        // Every list and every line of the log first, then the first file: after a hard end the next start knows the whole.
        void DropAll() { foreach (var p in parts) Drop(drive, p.Id); }
        foreach (var part in parts)
            if (!Begin(part)) { DropAll(); return null; }
        using var pin = Pin(drive);
        if (pin is null) { DropAll(); return null; }
        for (var i = 0; i < parts.Count; i++)
        {
            if (runner.Begin(parts[i])) continue;
            foreach (var p in parts.Take(i)) _log.Append(ActionLogFormat.Reconciled(p.Id, Untouched(p), _clock(), Reasons.NoteBatch, p.Group));
            DropAll();
            return BatchResult.NotStarted(plan);
        }
        var results = new List<BatchResult>();
        var before = 0;
        var broken = false;
        foreach (var part in parts)
        {
            var result = runner.Run(part, stop, Offset.Of(progress, before), begun: true, broken);
            broken = result.Broken;
            ListSaved &= Finish(result, drive, plan.Made);
            results.Add(result);
            before += part.Files.Count;
        }
        if (parts.Count > 1) ShareDates(plan.Id);
        return HoldingParts.Together(plan, results);

        static List<FileResult> Untouched(CleanupPlan p) => p.Files.Select(f => new FileResult(f.Path, f.Size, Outcome.Stopped, Reasons.StoppedBeforeFile)).ToList();
    }

    /// <summary>Counts on over the parts of one cleaning.</summary>
    private sealed class Offset(IProgress<int> to, int before) : IProgress<int>
    {
        public void Report(int value) => to.Report(before + value);

        public static IProgress<int>? Of(IProgress<int>? to, int before) => to is null || before == 0 ? to : new Offset(to, before);
    }

    /// <summary>
    /// Two parts can hold files of one folder. What Cetox left as its changed date is then known to the later part only; the
    /// others would take that date for a program's work (LOK-08), so the latest one goes into all their lists. A date a program
    /// left (a restore wrote it down as the one to come back to) is never passed on or replaced.
    /// </summary>
    private void ShareDates(string group)
    {
        var parts = Lists().Where(m => (m.Group ?? m.BatchId) == group && m.State == HoldingManifest.Held).ToList(); // an older Cetox drops the group of the first part
        static bool Programs(FolderDate d) => d.AfterUtc == d.ChangedUtc;
        var last = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in parts.SelectMany(m => m.Dates ?? []))
            if (d.AfterUtc is { } after && !Programs(d) && (!last.TryGetValue(d.Path, out var known) || after > known)) last[d.Path] = after;
        foreach (var m in parts)
        {
            bool Older(FolderDate d) => !Programs(d) && last.TryGetValue(d.Path, out var after) && d.AfterUtc != after;
            if (m.Dates is { } dates && dates.Any(Older)) ListSaved &= Write(m with { Dates = dates.Select(d => Older(d) ? d with { AfterUtc = last[d.Path] } : d).ToList() });
        }
    }

    /// <summary>Before the first file of a holding batch: the account folder is checked (made if needed) and the list
    /// with every planned file is written. False: do not start.</summary>
    public bool Begin(CleanupPlan plan)
    {
        ListNotWritten = false;
        if (plan.HoldingDrive is not { } drive || Check(drive, _sid, create: true) is not null) return false;
        var m = new HoldingManifest(HoldingManifest.CurrentVersion, plan.Id, drive.TrimEnd('\\').ToUpperInvariant(), plan.Made, HoldingManifest.Holding,
            // A file whose path is not plain (a folder really named like a short name, "backup~1") is left out: the safety
            // guard refuses that one file with its reason, and the rest of the batch runs (second review, short names).
            plan.Files.Where(f => string.Equals(SafetyGuard.Normal(f.Path), f.Path, StringComparison.Ordinal))
                .Select(f => new HeldEntry(f.Path, FileActions.HeldPath(drive, _sid, plan.Id, f.Path), f.Size)).ToList(), plan.KeepDays,
            Dates: Dates(HoldingManifest.FoldersOf(plan.Files.Where(f => string.Equals(SafetyGuard.Normal(f.Path), f.Path, StringComparison.Ordinal)))), Group: plan.Group);
        if (m.Problem() is not null) return false;
        // A list that could not be read back is refused before anything moves (inbox 63). Run never makes one: it splits (HLD-12).
        var tooLarge = m.TooLarge(HoldingManifest.CopiedFolders(plan.Files));
        if (tooLarge) Diag.Problem("holding", $"{plan.Id}: {plan.Files.Count} files are too many for one list");
        ListNotWritten = tooLarge || !Write(m);
        return !ListNotWritten;
    }

    private static List<FolderDate> Dates(IEnumerable<string> folders)
    {
        var dates = new List<FolderDate>();
        foreach (var d in folders)
            try
            {
                var info = new DirectoryInfo(d);
                if (info.Exists && !IsLink(d) && info.CreationTimeUtc.Year >= 1602 && info.LastWriteTimeUtc.Year >= 1602) dates.Add(new(d, info.CreationTimeUtc, info.LastWriteTimeUtc));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // then its date is not put back
        return dates;
    }

    private static DateTime? ChangedNow(string folder)
    {
        try { return Directory.Exists(folder) ? Directory.GetLastWriteTimeUtc(folder) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// After a hard end: the folders whose changed date is Cetox's own work, with that date. Every file Cetox moves changes the
    /// folder it lay in and, a moment before, the folder that mirrors it in the holding area. So when the folder was last changed
    /// together with its mirror, Cetox was the last one there; a later date is a program's (inbox 154). Read before anything
    /// is settled, because settling changes the mirrors.
    /// </summary>
    private Dictionary<string, DateTime> OwnDates(string drive, string batch, IEnumerable<FolderDate>? dates)
    {
        var own = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in dates ?? [])
            if (ChangedNow(d.Path) is { } now && ChangedNow(FileActions.HeldPath(drive, _sid, batch, d.Path)) is { } mirror && now <= mirror + SameMove)
                own[d.Path] = now;
        return own;
    }

    /// <summary>The folder of a partial copy gets the date the batch left it with, so that the next restore knows it for Cetox's own.</summary>
    private static void OnlyCetoxWasThere(HoldingManifest m, string folder)
    {
        try
        {
            if (m.Dates?.FirstOrDefault(d => string.Equals(d.Path, folder, StringComparison.OrdinalIgnoreCase)) is { } date && Directory.Exists(folder) && !IsLink(folder))
                Directory.SetLastWriteTimeUtc(folder, date.AfterUtc ?? date.ChangedUtc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Diag.Problem("recovery", "date not put back " + Diag.P(folder), ex); }
    }

    /// <summary>Whether a restored file is there, under its own name or as "name (restored)"; what cannot be seen is not said to be missing.</summary>
    private static bool IsBack(string original)
    {
        if (Seen(original) != false) return true;
        try
        {
            return Path.GetDirectoryName(original) is { } folder && Directory.Exists(folder)
                && Directory.GetFiles(folder, Path.GetFileNameWithoutExtension(original) + "*").Any(p => RestoreNames.IsNameFor(original, p));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    /// <summary>At most this long after the copy is in place its original is gone (a busy disk, and a drive with coarse times).</summary>
    private static readonly TimeSpan SameMove = TimeSpan.FromSeconds(3);

    /// <summary>After a cut-off restore: the folders that got files back get their dates, by the same rule as after a finished one.</summary>
    private static void PutDatesBackAfterCrash(HoldingManifest m, Dictionary<string, DateTime> own, Dictionary<string, DateTime?> now, DateTimeOffset restoreBegan, IEnumerable<string> restored)
    {
        var before = new Dictionary<string, DateTime?>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in m.Dates ?? [])
        {
            DateTime made;
            try { made = Directory.GetCreationTimeUtc(d.Path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            // Cetox was the last one there: the old date is right again. The restore itself made the folder: both dates are.
            before[d.Path] = !own.ContainsKey(d.Path) ? now[d.Path] : made >= restoreBegan.UtcDateTime ? null : d.ChangedUtc;
        }
        PutDatesBack(m, before, restored);
    }

    /// <summary>After a restore (also a stopped one): the folders that got files back get the dates they had before the
    /// batch, unless something other than Cetox changed them meanwhile (inbox 105).</summary>
    private static void PutDatesBack(HoldingManifest m, Dictionary<string, DateTime?> before, IEnumerable<string> restored)
    {
        var touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in restored)
            for (var d = Path.GetDirectoryName(path); d is { Length: > 3 } && before.ContainsKey(d) && touched.Add(d); d = Path.GetDirectoryName(d)) { }
        foreach (var d in (m.Dates ?? []).Where(d => touched.Contains(d.Path)))
            try
            {
                if (!Directory.Exists(d.Path) || IsLink(d.Path)) continue;
                var was = before[d.Path];
                if (was is null) Directory.SetCreationTimeUtc(d.Path, d.CreatedUtc);
                Directory.SetLastWriteTimeUtc(d.Path, d.Back(was));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Diag.Problem("restore", "date not put back " + Diag.P(d.Path), ex); }
    }

    /// <summary>The last <see cref="Begin"/> failed because the list could not be written on this PC (its own drive
    /// full, for example), not because of the holding drive: the message names the real cause (review D-05).</summary>
    public bool ListNotWritten { get; private set; }

    /// <summary>After the batch: the list names only the files really held, each with its fingerprint. A batch that
    /// held nothing is removed. After a crash the folders' dates come from <paramref name="afterCrash"/> (<see cref="OwnDates"/>):
    /// only a date Cetox itself left behind counts as Cetox's own work (review 0.15, inbox 154). False: the list could not be saved (the user is told; the next start sets it right).</summary>
    public bool Finish(BatchResult result, string drive, DateTimeOffset made, IReadOnlyDictionary<string, DateTime>? afterCrash = null)
    {
        var held = result.Files.Where(f => f.Outcome == Outcome.Done && f.HeldAt is not null)
            .Select(f => new HeldEntry(f.Path, f.HeldAt!, f.Size, f.Sha256 ?? Fingerprint(f.HeldAt!))).ToList();
        if (held.Count == 0)
        {
            Drop(drive.TrimEnd('\\'), result.BatchId);
            return true;
        }
        var folders = (result.Folders ?? []).Where(f => f.Outcome == Outcome.Done).Select(f => f.Path).ToList();
        // After a reinstall Cetox's own list is gone: the list beside the files still knows the batch's own keep time.
        var begun = Own(result.BatchId) ?? Read(Path.Join(UserRoot(drive, _sid), result.BatchId, "manifest.json"));
        var dates = begun?.Dates?.Select(d => d with { AfterUtc = afterCrash is null ? ChangedNow(d.Path) : afterCrash.TryGetValue(d.Path, out var own) ? own : null }).ToList();
        return Write(new HoldingManifest(HoldingManifest.CurrentVersion, result.BatchId, drive.TrimEnd('\\').ToUpperInvariant(), made, HoldingManifest.Held, held,
            begun?.KeepDays, folders.Count > 0 ? folders : null, dates is { Count: > 0 } ? dates : null, result.Group ?? begun?.Group)); // the batch's own keep time (leftovers: 30 days) stays
    }

    /// <summary>Every held batch in Cetox's own lists whose folder is on a drive connected now, oldest first. A batch
    /// whose drive letter changed is found on its new drive.</summary>
    public IReadOnlyList<HoldingManifest> Batches() =>
        HoldingParts.Together(Lists().Where(m => m.State == HoldingManifest.Held).Select(Locate).OfType<HoldingManifest>()).OrderBy(m => m.Made).ToList();

    /// <summary>A held batch Cetox cannot reach now. <see cref="DriveThere"/>: false when its drive is missing (locked,
    /// unplugged, failed); true when the drive is there but the batch's folder is gone or no longer safe to use.</summary>
    public sealed record AwayBatch(HoldingManifest Batch, bool DriveThere);

    /// <summary>Held batches Cetox cannot reach now, so the page says so instead of "nothing is held" (review D-02), and
    /// says which of the two it is (review 0.12, 3).</summary>
    public IReadOnlyList<AwayBatch> Unreachable() =>
        Lists().Where(m => m.State == HoldingManifest.Held && Locate(m) is null).GroupBy(m => DriveIsThere(m.Drive))
            .SelectMany(g => HoldingParts.Together(g).Select(m => new AwayBatch(m, g.Key))).OrderBy(a => a.Batch.Made).ToList();

    /// <summary>The stored lists a shown batch stands for, in the order they were held.</summary>
    private static IReadOnlyList<HoldingManifest> PartsOf(HoldingManifest batch) => batch.Parts.Count > 0 ? batch.Parts : [batch];

    /// <summary>The id its parts share; null for an ordinary batch.</summary>
    private static string? GroupOf(HoldingManifest batch) => batch.Parts.Count > 0 ? batch.BatchId : null;

    private static bool DriveIsThere(string drive)
    {
        try { return new DriveInfo(drive.TrimEnd('\\') + "\\").IsReady; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    /// <summary>
    /// The user's "Forget" for a batch whose drive is there but whose folder is gone or no longer safe (review 0.12, 3):
    /// only Cetox's own list goes, written to the action log first; nothing on any drive is touched. A batch on a
    /// missing drive is never forgotten this way (it may come back).
    /// </summary>
    public bool Forget(HoldingManifest batch) => PartsOf(batch).Aggregate(true, (all, part) => ForgetPart(part, GroupOf(batch)) && all);

    private bool ForgetPart(HoldingManifest m, string? group)
    {
        if (!DriveIsThere(m.Drive) || Locate(m) is not null) return false;
        if (!_log.Append(ActionLogFormat.Note("forgotten", m.BatchId, _clock(), m.Files.Select(f => f.Original), group))) return false;
        try { File.Delete(IndexPath(m.BatchId)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Diag.Problem("holding", $"{m.BatchId}: could not forget", ex);
            return false;
        }
        Diag.Info("holding", $"{m.BatchId}: forgotten by the user ({m.Files.Count} files no longer reachable)");
        return true;
    }

    /// <summary>The list was saved after the last <see cref="Restore"/> or <see cref="Remove"/> (review D-06): false means
    /// the batch may still show files that were already put back or removed, and the page says so.</summary>
    public bool ListSaved { get; private set; } = true;

    /// <summary>
    /// D-061 (review R-01): batches held by this account that have no list in Cetox's own folder (Cetox was uninstalled,
    /// which removes that folder, and installed again) are found again from the copy beside the held files. Checked
    /// before use, against a damaged or stale copy: only in this account's own private holding folder (owned by the
    /// account, not open to others, not a link); the copy must be sound, name the folder it is in, be a finished batch
    /// and carry a fingerprint for every file; held places are worked out again from the folder, never taken from the
    /// copy; only files that are really there with their listed size are taken. A restore then still checks each
    /// file's fingerprint. Under the action lock at start. Each batch found is written to the action log.
    /// </summary>
    public IReadOnlyList<HoldingManifest> FindAgain()
    {
        // A batch with any list file here, even a damaged one, is known: the copy never replaces Cetox's own list.
        bool Known(string id) => File.Exists(IndexPath(id));
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var found = new List<HoldingManifest>();
        foreach (var d in _holdDrives())
        {
            var drive = d.TrimEnd('\\').ToUpperInvariant();
            if (Check(drive, _sid, create: false) is not null) continue;
            string[] folders;
            try { folders = Directory.GetDirectories(UserRoot(drive, _sid)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var folder in folders)
            {
                var id = Path.GetFileName(folder);
                if (!HoldingManifest.BatchIdPattern.IsMatch(id) || known.Contains(id) || Known(id) || IsLink(folder)) continue;
                if (Read(Path.Join(folder, "manifest.json")) is not { } copy || Trusted(copy, drive, id) is not { } m) continue;
                if (!Write(m)) continue;
                known.Add(id);
                found.Add(m);
                if (!_log.Append(ActionLogFormat.Note("found-again", id, _clock(), [$"{m.Files.Count} files on {drive}"], m.Group)))
                    Diag.Problem("holding", $"{id}: found again, but the action log line could not be written"); // review 0.12, 9
                Diag.Info("holding", $"{id}: found again on {drive} from the copy beside the files ({m.Files.Count} files)");
            }
        }
        return HoldingParts.Together(found);
    }

    private HoldingManifest? Trusted(HoldingManifest copy, string drive, string id)
    {
        if (!string.Equals(copy.BatchId, id, StringComparison.Ordinal) || copy.State != HoldingManifest.Held || copy.Problem() is not null) return null;
        if (copy.Files.Count == 0 || copy.Files.Any(f => f.Sha256 is null)) return null; // every file must be checkable
        // Only files that are really there with their listed size: a stale copy (files restored or removed later, its
        // update lost) never brings back what is gone (review 0.12, 4).
        var files = copy.Files.Select(f => f with { Held = FileActions.HeldPath(drive, _sid, id, f.Original) })
            .Where(f => HeldThere(f.Held, f.Size)).ToList();
        return files.Count == 0 ? null : copy with { Drive = drive, Files = files };
    }

    private static bool HeldThere(string path, long size)
    {
        try { return !IsLink(path) && new FileInfo(path) is { Exists: true } info && info.Length == size; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    /// <summary>Cetox's own lists that are sound (a damaged one is skipped, never fatal, and left for people to see).</summary>
    private List<HoldingManifest> Lists()
    {
        var list = new List<HoldingManifest>();
        try
        {
            if (!Directory.Exists(_index)) return list;
            foreach (var file in Directory.GetFiles(_index, "*.json"))
                if (Known(file) is { } m && string.Equals(Path.GetFileName(file), m.BatchId + ".json", StringComparison.OrdinalIgnoreCase)) list.Add(m);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return list;
    }

    private static HoldingManifest? Read(string file)
    {
        try
        {
            var info = new FileInfo(file);
            if (!info.Exists || info.Length > HoldingManifest.MaxBytes) return null;
            return HoldingManifest.FromUtf8(File.ReadAllBytes(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Lists already read and not written since, as long as somebody still uses them: the page asks again after every
    /// step, and a large list takes a second to read (HLD-12). Only for showing; an action reads its list anew (<see cref="Own"/>).</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long Length, DateTime Written, WeakReference<HoldingManifest> List)> _read = new(StringComparer.OrdinalIgnoreCase);

    private HoldingManifest? Known(string file)
    {
        try
        {
            var info = new FileInfo(file);
            if (_read.TryGetValue(file, out var was) && info.Exists && was.Length == info.Length && was.Written == info.LastWriteTimeUtc && was.List.TryGetTarget(out var known)) return known;
            var m = Read(file);
            if (m is not null) _read[file] = (info.Length, info.LastWriteTimeUtc, new(m));
            return m;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private HoldingManifest? Own(string batchId) =>
        HoldingManifest.BatchIdPattern.IsMatch(batchId) ? Read(IndexPath(batchId)) : null;

    /// <summary>The batch with the drive its folder is on now; null when no connected drive has it (or the folder there
    /// is not safe to use).</summary>
    private HoldingManifest? Locate(HoldingManifest m)
    {
        if (Usable(m.Drive, m.BatchId)) return m;
        foreach (var d in _holdDrives())
        {
            var drive = d.TrimEnd('\\');
            if (string.Equals(drive, m.Drive, StringComparison.OrdinalIgnoreCase) || !Usable(drive, m.BatchId)) continue;
            // The drive letter changed. The list follows when Cetox next writes it, under the action lock (restore,
            // removal, start); only reading here, so two windows never overwrite each other's list (second review, 6).
            return m with { Drive = drive.ToUpperInvariant(), Files = m.Files.Select(f => f with { Held = FileActions.HeldPath(drive, _sid, m.BatchId, f.Original) }).ToList() };
        }
        return null;
    }

    /// <summary>The batch where it can be reached now: its folder found (perhaps under a new drive letter), or its own
    /// drive usable even if the folder is missing (nothing was held yet). Null: the drive cannot be reached now.</summary>
    private HoldingManifest? Reachable(HoldingManifest m) => Locate(m) ?? (Check(m.Drive, _sid, create: false) is null ? m : null);

    private bool Usable(string drive, string batchId)
    {
        try
        {
            var folder = Folder(drive, batchId);
            return Directory.Exists(folder) && !IsLink(folder) && Check(drive, _sid, create: false) is null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    private static IEnumerable<string> FixedDrives()
    {
        foreach (var d in DriveInfo.GetDrives())
        {
            bool ok;
            try { ok = d.DriveType == DriveType.Fixed && d.IsReady && !Protection.IsUsb(d.Name); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ok = false; }
            if (ok) yield return d.Name.TrimEnd('\\');
        }
    }

    /// <summary>The result for every file when Cetox did not act on the batch at all.</summary>
    private static List<FileResult> Untouched(HoldingManifest batch, Outcome outcome, string reason) =>
        batch.Files.Select(f => new FileResult(f.Original, f.Size, outcome, reason)).ToList();

    /// <summary>Moves a batch's files back. Each file ends with one result; files not restored stay held and listed.
    /// Works from Cetox's own list of the batch as it is now, never from the copy passed in.</summary>
    public IReadOnlyList<FileResult> Restore(HoldingManifest batch, RestoreConflict conflict, IReadOnlySet<string>? only = null, IProgress<int>? progress = null,
        CancellationToken stop = default)
    {
        ListSaved = true;
        // The lines of all parts first, then the first file (HLD-12): after a hard end the next start knows the whole.
        var all = PartsOf(batch).Where(p => only is null || p.Files.Any(f => only.Contains(f.Original))).ToList();
        var begun = _clock();
        var here = all.Select(p => Own(p.BatchId) is { State: HoldingManifest.Held } own ? Locate(own) : null).ToList();
        for (var i = 0; i < all.Count; i++)
        {
            if (here[i] is not { } m || _log.Append(ActionLogFormat.Note("restore-started", m.BatchId, _clock(),
                    m.Files.Select(f => f.Original).Where(p => only?.Contains(p) != false), GroupOf(batch), GroupOf(batch) is null ? null : begun))) continue;
            foreach (var p in here.Take(i).OfType<HoldingManifest>()) _log.Append(ActionLogFormat.Reconciled(p.BatchId, [], _clock(), Reasons.NoteRestored, GroupOf(batch), begun));
            return Untouched(batch, Outcome.Stopped, Reasons.Log);
        }
        var results = new List<FileResult>();
        for (var i = 0; i < all.Count; i++)
            results.AddRange(here[i] is { } m ? RestorePart(m, conflict, only, Offset.Of(progress, results.Count), stop, GroupOf(batch), begun) : Untouched(all[i], Outcome.Failed, Reasons.BatchNotFound));
        return results;
    }

    private List<FileResult> RestorePart(HoldingManifest m, RestoreConflict conflict, IReadOnlySet<string>? only, IProgress<int>? progress, CancellationToken stop, string? group, DateTimeOffset begun)
    {
        var times = PartTimes.Start();
        var before = (m.Dates ?? []).DistinctBy(d => d.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(d => d.Path, d => ChangedNow(d.Path), StringComparer.OrdinalIgnoreCase);
        // A program used a folder since the batch: its date of now is the one to come back to, also for the next start when this
        // restore is cut off (inbox 154).
        bool Used(FolderDate d) => before[d.Path] is { } was && was != d.AfterUtc && was != d.ChangedUtc;
        if (m.Dates is { } known && known.Any(Used))
        {
            m = m with { Dates = known.Select(d => Used(d) ? d with { ChangedUtc = before[d.Path]!.Value, AfterUtc = before[d.Path] } : d).ToList() };
            Write(m); // not saved: only this restore knows, as before
        }
        var results = new List<FileResult>();
        var stay = new List<HeldEntry>();
        foreach (var f in m.Files)
        {
            if (only is not null && !only.Contains(f.Original)) { stay.Add(f); continue; }
            if (stop.IsCancellationRequested) { stay.Add(f); results.Add(new(f.Original, f.Size, Outcome.Stopped)); continue; } // stays held
            var target = f.Original;
            if (File.Exists(target) || Directory.Exists(target))
            {
                if (conflict == RestoreConflict.Skip) { stay.Add(f); results.Add(new(f.Original, f.Size, Outcome.SkippedChanged, Reasons.NewerFile)); progress?.Report(results.Count); continue; }
                target = RestoreNames.Free(f.Original, p => File.Exists(p) || Directory.Exists(p));
            }
            if (f.Sha256 is null)
            {
                stay.Add(f);
                results.Add(new(f.Original, f.Size, Outcome.Failed, Reasons.NoFingerprint));
                progress?.Report(results.Count);
                continue;
            }
            var held = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
            using var source = FileActions.Open(held, f.Size, null, read: true, out var fail, out var facts);
            var r = source is null ? fail : FileActions.MoveChecked(source, facts, target, Path.GetPathRoot(target)?.TrimEnd('\\') ?? target, f.Sha256, stop);
            if (r.Kind == ActKind.Done) results.Add(new(f.Original, f.Size, Outcome.Done, target == f.Original ? null : Reasons.With(Reasons.RestoredAs, Path.GetFileName(target)), target));
            else
            {
                stay.Add(f);
                results.Add(new(f.Original, f.Size, r.Kind switch { ActKind.InUse => Outcome.SkippedInUse, ActKind.Stopped => Outcome.Stopped, _ => Outcome.Failed },
                    r.Kind == ActKind.Gone ? r.Reason ?? Reasons.HeldMissing : r.Reason));
            }
            progress?.Report(results.Count);
        }
        // Empty folders the batch removed (copied folders, inbox 49) come back with a full restore; making an empty
        // folder can never overwrite anything.
        var stopped = stop.IsCancellationRequested && stay.Count > 0;
        if (only is null && !stopped)
            foreach (var d in m.Folders ?? [])
            {
                try { Directory.CreateDirectory(d); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { results.Add(new(d, 0, Outcome.Failed, ex.Message)); }
            }
        PutDatesBack(m, before, results.Where(r => r.Outcome == Outcome.Done).Select(r => r.Path));
        if (stay.Count < m.Files.Count || m.Files.Count == 0) // otherwise the list is right as it is
            using (PartTimes.Time("list")) Keep(only is null && !stopped ? m with { Folders = null } : m, stay);
        using (PartTimes.Time("log")) _log.Append(ActionLogFormat.Reconciled(m.BatchId, results, _clock(), Reasons.NoteRestored, group, group is null ? null : begun));
        Diag.Info("restore", $"{m.BatchId}: {times.Finish()}");
        Summary("restore", m.BatchId, results);
        return results;
    }

    /// <summary>Deletes the held copies of the given batches (the user clicked "Remove" or confirmed the expired list).
    /// A copy that is not there any more is reported as such; a copy that changed is left alone.</summary>
    public IReadOnlyList<FileResult> Remove(IEnumerable<HoldingManifest> batches, IProgress<int>? progress = null, CancellationToken stop = default)
    {
        ListSaved = true;
        var results = new List<FileResult>();
        var begun = _clock();
        foreach (var shown in batches)
        {
            if (stop.IsCancellationRequested) { results.AddRange(Untouched(shown, Outcome.Stopped, Reasons.StopBeforeBatch)); continue; }
            // As in a restore: the lines of all its parts first, then the first file (HLD-12).
            var (group, parts) = (GroupOf(shown), PartsOf(shown));
            var here = parts.Select(p => Own(p.BatchId) is { State: HoldingManifest.Held } own ? Locate(own) : null).ToList();
            var open = 0;
            while (open < parts.Count && (here[open] is not { } p || _log.Append(ActionLogFormat.Note("remove-started", p.BatchId, _clock(), p.Files.Select(f => f.Original), group, group is null ? null : begun)))) open++;
            if (open < parts.Count)
            {
                foreach (var p in here.Take(open).OfType<HoldingManifest>()) _log.Append(ActionLogFormat.Reconciled(p.BatchId, [], _clock(), Reasons.RemovedFromHolding, group, begun));
                results.AddRange(Untouched(shown, Outcome.Stopped, Reasons.Log));
                continue;
            }
            for (var i = 0; i < parts.Count; i++)
                if (here[i] is { } m) RemovePart(m, group);
                else results.AddRange(Untouched(parts[i], Outcome.Failed, Reasons.BatchNotFound));
        }
        return results;

        void RemovePart(HoldingManifest m, string? group)
        {
            var stay = new List<HeldEntry>();
            var mine = new List<FileResult>();
            foreach (var f in m.Files)
            {
                if (stop.IsCancellationRequested) { stay.Add(f); mine.Add(new(f.Original, f.Size, Outcome.Stopped)); continue; }
                var path = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
                using var held = FileActions.Open(path, f.Size, null, read: false, out var fail, out _);
                var r = held is null ? fail : FileActions.DeleteOpened(held);
                if (r.Kind == ActKind.Done) mine.Add(new(f.Original, f.Size, Outcome.Done, Reasons.RemovedFromHolding));
                else if (r.Kind == ActKind.Gone && r.Reason is null) mine.Add(new(f.Original, f.Size, Outcome.Done, Reasons.GoneFromHolding));
                else
                {
                    stay.Add(f);
                    mine.Add(new(f.Original, f.Size, r.Kind == ActKind.InUse ? Outcome.SkippedInUse : Outcome.Failed,
                        r.Kind == ActKind.Gone ? Reasons.HeldChanged : r.Reason));
                }
                progress?.Report(results.Count + mine.Count);
            }
            Keep(m, stay);
            _log.Append(ActionLogFormat.Reconciled(m.BatchId, mine, _clock(), Reasons.RemovedFromHolding, group, group is null ? null : begun));
            Summary("holding remove", m.BatchId, mine);
            results.AddRange(mine);
        }
    }

    /// <summary>The diagnostic log: counts per outcome, then the first files that were not done, with the reason.</summary>
    private static void Summary(string area, string batch, IReadOnlyList<FileResult> results)
    {
        Diag.Info(area, $"{batch}: " + string.Join(", ", results.GroupBy(r => r.Outcome).Select(g => $"{g.Key} {g.Count():N0}")));
        // Files left because of Stop are in the line above with their number, not a line each (inbox 104).
        foreach (var r in results.Where(r => r.Outcome is not (Outcome.Done or Outcome.Stopped)).Take(100))
            Diag.Problem(area, $"{batch}: {r.Outcome} {Diag.P(r.Path)}" + (r.Reason is { } why ? ": " + why : ""));
    }

    /// <summary>The batch keeps the files still held; with none left, its list and folder go.</summary>
    private void Keep(HoldingManifest m, List<HeldEntry> stay)
    {
        if (stay.Count == 0)
        {
            Drop(m.Drive, m.BatchId);
            ListSaved &= !File.Exists(IndexPath(m.BatchId));
        }
        else ListSaved &= Write(m with { Files = stay });
        if (!ListSaved) Diag.Problem("holding", $"{m.BatchId}: the holding list could not be saved");
    }

    /// <summary>A batch with no file held any more: its list always goes (second review 0.5, finding 2). Its folder goes
    /// too unless something other than Cetox's own copy of the list and partial copies is still in it; such leftovers
    /// stay where they are and are written to the log, never deleted unseen. A partial copy that recovery kept because its
    /// original is gone is such a leftover: it may be the only copy (second review D-23).</summary>
    private void Drop(string drive, string batchId)
    {
        // The copy beside the files goes first, so a later reinstall can never bring the batch back (review 0.12, 4).
        try
        {
            var batchFolder = Folder(drive, batchId);
            if (Directory.Exists(batchFolder) && !IsLink(batchFolder) && !IsLink(UserRoot(drive, _sid))) File.Delete(Path.Join(batchFolder, "manifest.json"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Diag.Problem("holding", $"{batchId}: copy of the list not deleted", ex); }
        try { File.Delete(IndexPath(batchId)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var left = new List<string>();
        var folder = Folder(drive, batchId);
        try
        {
            if (!Directory.Exists(folder)) return;
            if (IsLink(folder)) { left.Add(folder); return; }
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false };
            foreach (var link in Directory.EnumerateFileSystemEntries(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }).Where(IsLink))
                left.Add(link);
            if (left.Count > 0) return;
            foreach (var file in Directory.EnumerateFiles(folder, "*", options))
            {
                var name = Path.GetFileName(file);
                var own = name.StartsWith("manifest.json", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetDirectoryName(file), folder, StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith(".cetox-partial", StringComparison.OrdinalIgnoreCase);
                if (!own) { left.Add(file); continue; }
                try { File.Delete(file); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { left.Add(file); }
            }
            if (left.Count == 0) Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { left.Add(folder); }
        finally
        {
            if (left.Count > 0) _log.Append(ActionLogFormat.Note("holding-leftovers", batchId, _clock(), left));
        }
    }

    /// <summary>
    /// At start, under the action lock: works out from the disk what happened when Cetox stopped in the middle (crash,
    /// power cut) of a batch, a restore or a removal, and when a batch's list could not be saved at its end. Lists are
    /// set right and a "reconciled" line written. Only Cetox's own partial copies are deleted, and only while the file
    /// they were copied from still exists. Returns what was found, for the user to see.
    /// </summary>
    public IReadOnlyList<BrokenOff> Reconcile()
    {
        var found = new List<BrokenOff>();
        var lines = _log.ReadAll();
        var parsed = ActionLogFormat.Parse(lines);
        var groups = Lists().Where(m => m.Group is not null).Select(m => (m.BatchId, m.Group!)).Concat(parsed.Where(l => l.Group is not null).Select(l => (l.Batch, l.Group!)))
            .DistinctBy(p => p.Item1).ToDictionary(p => p.Item1, p => p.Item2, StringComparer.Ordinal); // which part belongs to which cleaning (HLD-12)
        foreach (var first in groups.Values.Distinct().ToList()) groups.TryAdd(first, first);
        var unfinished = ActionLogFormat.Unfinished(lines);
        foreach (var started in unfinished)
        {
            var holding = started.Way == RemoveWay.HoldingArea && started.Drive is not null;
            string? drive = null;
            var dates = new Dictionary<string, DateTime>();
            var incomplete = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (holding)
            {
                // Where the batch is now. A holding drive that cannot be reached (locked, not yet mounted, new letter not
                // found) is left for the next start: nothing is concluded from files that cannot be seen (second review, 1).
                drive = Own(started.Batch) is { } own ? Reachable(own)?.Drive : Check(started.Drive!, _sid, create: false) is null ? started.Drive : null;
                if (drive is null) continue;
                dates = OwnDates(drive, started.Batch, (Own(started.Batch) ?? Read(Path.Join(UserRoot(drive, _sid), started.Batch, "manifest.json")))?.Dates);
                foreach (var f in started.Files ?? [])
                {
                    var held = FileActions.HeldPath(drive, _sid, started.Batch, f.Path);
                    if (SettlePartial(held, f.Size, Seen(f.Path)) is { } left) incomplete[f.Path] = left;
                    SettleDuplicate(held, f.Path);
                }
                // Said and logged at once, and under a name of its own, so no later step takes it for Cetox's own rest
                // (helper review 0.14, 1).
                if (incomplete.Count > 0) _log.Append(ActionLogFormat.Note("holding-leftovers", started.Batch, _clock(), incomplete.Values));
            }
            var results = ActionLogFormat.Reconcile(started, Seen, p => holding ? FileActions.HeldPath(drive!, _sid, started.Batch, p) : null)
                .Select(r => r.HeldAt is { } h ? r with { Sha256 = Fingerprint(h) }
                    : incomplete.TryGetValue(r.Path, out var rest) ? r with { Outcome = Outcome.Failed, Reason = Reasons.With(Reasons.CopyKeptAs, rest) } : r).ToList();
            if (holding) Finish(new BatchResult(started.Batch, RemoveWay.HoldingArea, results, true, true, Group: started.Group), drive!, started.Time, afterCrash: dates);
            _log.Append(ActionLogFormat.Reconciled(started.Batch, results, _clock(), Reasons.NoteBatch, started.Group));
            found.Add(new(started.Batch, results, holding ? BrokenOffKind.Holding : BrokenOffKind.Cleaning, started.Time, results.Count(r => r.HeldAt is not null)));
        }
        // A batch that ended but whose list stayed "holding" (the list could not be saved at the end, review 0.5, 1).
        var open = unfinished.Select(u => u.Batch).ToHashSet(StringComparer.Ordinal);
        foreach (var listed in Lists().Where(m => m.State == HoldingManifest.Holding && !open.Contains(m.BatchId)))
        {
            if (Reachable(listed) is not { } m) continue; // its drive cannot be reached now: next start
            var dates = OwnDates(m.Drive, m.BatchId, m.Dates);
            var results = m.Files.Select(f =>
            {
                var held = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
                SettleDuplicate(held, f.Original);
                return File.Exists(held)
                    ? new FileResult(f.Original, f.Size, Outcome.Done, null, held, Fingerprint(held))
                    : new FileResult(f.Original, f.Size, Outcome.Stopped, File.Exists(f.Original) ? Reasons.NotMoved : Reasons.NotInHolding);
            }).ToList();
            Finish(new BatchResult(m.BatchId, RemoveWay.HoldingArea, results, true, true), m.Drive, m.Made, afterCrash: dates);
            _log.Append(ActionLogFormat.Reconciled(m.BatchId, results, _clock(), Reasons.NoteListSetRight, m.Group));
            found.Add(new(m.BatchId, results, BrokenOffKind.ListSetRight, m.Made, results.Count(r => r.HeldAt is not null)));
        }
        var restored = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var partials = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase); // each folder listed once (second review, 4)
        foreach (var note in ActionLogFormat.UnfinishedNotes(lines, "restore-started").Concat(ActionLogFormat.UnfinishedNotes(lines, "remove-started")))
        {
            var restoring = note.Type == "restore-started";
            var results = new List<FileResult>();
            int? stillHere = null; // null: its list is there but cannot be read, so nothing can be said about it
            if (Own(note.Batch) is { } own)
            {
                if (Reachable(own) is not { } m) continue; // its drive cannot be reached now: next start
                var (dates, now) = (OwnDates(m.Drive, m.BatchId, m.Dates), (m.Dates ?? []).DistinctBy(d => d.Path, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(d => d.Path, d => ChangedNow(d.Path), StringComparer.OrdinalIgnoreCase));
                var named = (note.Files ?? []).Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var stay = new List<HeldEntry>();
                var cutAt = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase); // folders with a partial copy, and when it began
                foreach (var f in m.Files)
                {
                    var held = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
                    if (Seen(held) is not { } stillHeld) { stay.Add(f); continue; } // cannot be seen now: it stays on the list
                    if (restoring && stillHeld && named.Contains(f.Original))
                    {
                        if (SettleRestorePartials(f.Original, partials) is { } cut) cutAt[Path.GetDirectoryName(f.Original)!] = cut;
                        // Back in its place, only the held copy was not deleted yet: restored, not both (second review D-24).
                        SettleRestored(held, f, restored);
                        stillHeld = File.Exists(held);
                    }
                    if (stillHeld) stay.Add(f);
                    else if (named.Contains(f.Original) && (!restoring || IsBack(f.Original))) results.Add(new(f.Original, f.Size, Outcome.Done, restoring ? Reasons.RestoredBeforeStop : Reasons.RemovedBeforeStop));
                    else results.Add(new(f.Original, f.Size, Outcome.Failed, Reasons.HeldMissing)); // never dropped without a word
                }
                // A folder whose last change was the beginning of a partial copy: that was Cetox too (review part 2, 5).
                foreach (var (folder, began) in cutAt)
                    if (now.TryGetValue(folder, out var last) && last is { } at && at <= began + SameMove) { dates[folder] = at; OnlyCetoxWasThere(m, folder); }
                if (restoring) PutDatesBackAfterCrash(m, dates, now, note.Time, results.Where(r => r.Outcome == Outcome.Done).Select(r => r.Path));
                Keep(m, stay);
                stillHere = stay.Count;
            }
            else if (!File.Exists(IndexPath(note.Batch)))
            {
                // The list goes only when nothing is held any more: all of it was done, only the closing line is missing (ACT-06).
                results.AddRange((note.Files ?? []).Select(f => !restoring || IsBack(f.Path)
                    ? new FileResult(f.Path, f.Size, Outcome.Done, restoring ? Reasons.RestoredBeforeStop : Reasons.RemovedBeforeStop)
                    : new FileResult(f.Path, f.Size, Outcome.Failed, Reasons.HeldMissing)));
                stillHere = 0;
            }
            _log.Append(ActionLogFormat.Reconciled(note.Batch, results, _clock(),
                restoring ? Reasons.NoteRestore : Reasons.NoteRemoval, note.Group, note.Begun));
            if (stillHere is { } count) found.Add(new(note.Batch, results, restoring ? BrokenOffKind.Restore : BrokenOffKind.Removal, note.Begun ?? note.Time, count));
        }
        return AsOne(found, parsed, groups);
    }

    /// <summary>What was found about the parts of one cleaning as one (HLD-12): with the parts that had ended before, so the
    /// counts are those of the whole work.</summary>
    private List<BrokenOff> AsOne(List<BrokenOff> found, IReadOnlyList<ActionLogFormat.Line> parsed, Dictionary<string, string> groups)
    {
        var said = new List<BrokenOff>();
        foreach (var g in found.GroupBy(f => groups.GetValueOrDefault(f.Batch, f.Batch), StringComparer.Ordinal))
        {
            var parts = g.ToList();
            if (!groups.ContainsKey(parts[0].Batch)) { said.AddRange(parts); continue; }
            if (parts.Any(p => p.Kind is BrokenOffKind.Holding or BrokenOffKind.ListSetRight)) ShareDates(g.Key);
            var held = Lists().Where(m => (m.Group ?? m.BatchId) == g.Key && m.State == HoldingManifest.Held).Sum(m => m.Files.Count);
            // A part that had ended and only had no list yet belongs to the same broken-off cleaning.
            if (parts.Any(p => p.Kind == BrokenOffKind.Holding))
                parts = parts.Select(p => p.Kind == BrokenOffKind.ListSetRight ? p with { Kind = BrokenOffKind.Holding } : p).ToList();
            foreach (var same in parts.GroupBy(p => (p.Kind, Began: p.Kind is BrokenOffKind.Restore or BrokenOffKind.Removal ? p.Began : default)))
            {
                var here = same.Select(p => p.Batch).ToHashSet(StringComparer.Ordinal);
                var ended = parsed.Where(l => l.Group == g.Key && !here.Contains(l.Batch) && (same.Key.Kind is BrokenOffKind.Restore or BrokenOffKind.Removal
                        ? l.Type == "reconciled" && l.Begun == same.Key.Began
                        : l.Type == "finished" || l is { Type: "reconciled", Note: Reasons.NoteBatch or Reasons.NoteListSetRight })) // closed by an earlier recovery that was cut off too
                    .GroupBy(l => l.Batch, StringComparer.Ordinal).Select(l => l.Last()).SelectMany(l => l.Results ?? []).Select(r => new FileResult(r.Path, r.Size, r.Outcome, r.Reason));
                said.Add(new(g.Key, ended.Concat(same.SelectMany(p => p.Results)).ToList(), same.Key.Kind, same.Min(p => p.Began), held));
            }
        }
        return said;
    }

    /// <summary>Cetox stopped after the held copy got its name but before the original was deleted: both exist. The held
    /// copy goes only when its content is the original's (then nothing is lost); otherwise both stay.</summary>
    private static void SettleDuplicate(string held, string original)
    {
        try
        {
            if (!File.Exists(held) || !File.Exists(original) || IsLink(held) || IsLink(original)) return;
            if (new FileInfo(held).Length != new FileInfo(original).Length) return;
            if (Fingerprint(held) is { } a && a == Fingerprint(original))
            {
                File.SetAttributes(held, FileAttributes.Normal);
                File.Delete(held);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Whether a file is there; null when Windows does not let Cetox see it or its drive is away.</summary>
    private static bool? Seen(string path)
    {
        try { return (File.GetAttributes(path) & FileAttributes.Directory) == 0; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return Path.GetPathRoot(path) is { Length: > 0 } root && DriveIsThere(root) ? false : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
    }

    /// <summary>A cut-off restore that had already put the file back, under its own name or as "name (restored)": the held
    /// copy goes when that file holds exactly the same.</summary>
    private static void SettleRestored(string held, HeldEntry f, Dictionary<string, string[]> restored)
    {
        try
        {
            if (Path.GetDirectoryName(f.Original) is not { } folder || !Directory.Exists(folder)) return;
            if (!restored.TryGetValue(folder, out var named)) restored[folder] = named = Directory.GetFiles(folder, "* (restored*"); // once per folder: there can be very many files
            foreach (var back in named.Prepend(f.Original).Where(p => RestoreNames.IsNameFor(f.Original, p)))
            {
                SettleDuplicate(held, back);
                if (!File.Exists(held)) return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>A partial copy left in the holding folder: deleted while the original still exists; kept and named
    /// properly when the original is gone and the copy is complete (the rename did not reach the disk). Otherwise, also when
    /// Windows does not let Cetox see the original, it may be all there is: it stays as "name.cetox-incomplete".</summary>
    /// <returns>The path of a copy that stays for the user to see; null when nothing is left to say.</returns>
    private static string? SettlePartial(string held, long size, bool? sourceExists)
    {
        var partial = held + ".cetox-partial";
        try
        {
            if (File.Exists(held + ".cetox-incomplete")) return held + ".cetox-incomplete"; // recovery itself was cut off
            if (!File.Exists(partial) || IsLink(partial)) return null;
            if (sourceExists == true || File.Exists(held)) { File.Delete(partial); return null; } // the file itself is there, or held complete
            if (sourceExists == false && new FileInfo(partial).Length == size) { File.Move(partial, held); return null; }
            File.Move(partial, held + ".cetox-incomplete");
            return held + ".cetox-incomplete";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Diag.Problem("recovery", "a partial copy could not be settled: " + Diag.P(partial), ex);
            return File.Exists(partial) && sourceExists != true ? partial : null;
        }
    }

    /// <summary>Partial copies a cut-off restore left next to the original (called only while the held copy still
    /// exists, so nothing was lost): only names Cetox itself would have used for that file are deleted. Each folder is
    /// listed once.</summary>
    /// <returns>When the partial copy that went was begun; null when there was none.</returns>
    private static DateTime? SettleRestorePartials(string original, Dictionary<string, string[]> partials)
    {
        DateTime? began = null;
        try
        {
            var folder = Path.GetDirectoryName(original);
            if (folder is null) return null;
            if (!partials.TryGetValue(folder, out var inFolder))
                partials[folder] = inFolder = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.cetox-partial") : [];
            foreach (var partial in inFolder)
                if (RestoreNames.IsNameFor(original, partial[..^".cetox-partial".Length]) && File.Exists(partial) && !IsLink(partial))
                {
                    var at = File.GetCreationTimeUtc(partial);
                    File.Delete(partial);
                    began = at;
                }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return began;
    }

    private static string? Fingerprint(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Saves Cetox's own list (temporary file, flush, rename; three tries, as antivirus may hold a new file for
    /// a moment) and then the copy for people next to the held files. True when Cetox's own list was saved.</summary>
    private bool Write(HoldingManifest m)
    {
        var json = m.ToUtf8();
        // The list lives on the Windows drive: on a full disk the reserve makes room once (review D-05).
        var ok = Atomic(IndexPath(m.BatchId), json, tries: 3)
            || (LogReserve.Full(_index) && LogReserve.Release() && Atomic(IndexPath(m.BatchId), json, tries: 1));
        // The copy beside the files (D-061): what a reinstalled Cetox finds again. Its failure only costs that.
        if (ok && Check(m.Drive, _sid, create: false) is null
            && !Atomic(Path.Join(Folder(m.Drive, m.BatchId), "manifest.json"), json, tries: 3))
            Diag.Problem("holding", $"{m.BatchId}: the copy of the list beside the held files could not be written");
        return ok;
    }

    private static bool Atomic(string path, byte[] bytes, int tries)
    {
        for (var attempt = 1; ; attempt++)
        {
            var temp = path + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                {
                    stream.Write(bytes);
                    stream.Flush(flushToDisk: true);
                }
                File.Move(temp, path, overwrite: true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                try { File.Delete(temp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                if (attempt >= tries) return false;
                Thread.Sleep(150);
            }
        }
    }
}
