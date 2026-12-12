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
/// app folder (%LOCALAPPDATA%\Cetox\holding). That list is the only one Cetox trusts. The "manifest.json" next to the
/// held files is a copy for people and is never read. Held places are always worked out again from the batch folder
/// and the original path; a file is put back only if its fingerprint matches.</item>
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
            var owner = new DirectoryInfo(mine).GetAccessControl(AccessControlSections.Owner).GetOwner(typeof(SecurityIdentifier))?.Value;
            if (owner != sid && owner != Administrators && owner != LocalSystem) return "the account's holding folder belongs to someone else";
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

    /// <summary>Before the first file of a holding batch: the account folder is checked (made if needed) and the list
    /// with every planned file is written. False: do not start.</summary>
    public bool Begin(CleanupPlan plan)
    {
        if (plan.HoldingDrive is not { } drive || Check(drive, _sid, create: true) is not null) return false;
        var m = new HoldingManifest(HoldingManifest.CurrentVersion, plan.Id, drive.TrimEnd('\\').ToUpperInvariant(), plan.Made, HoldingManifest.Holding,
            plan.Files.Select(f => new HeldEntry(f.Path, FileActions.HeldPath(drive, _sid, plan.Id, f.Path), f.Size)).ToList());
        return m.Problem() is null && Write(m);
    }

    /// <summary>After the batch: the list names only the files really held, each with its fingerprint. A batch that
    /// held nothing is removed. False: the list could not be saved (the user is told; the next start sets it right).</summary>
    public bool Finish(BatchResult result, string drive, DateTimeOffset made)
    {
        var held = result.Files.Where(f => f.Outcome == Outcome.Done && f.HeldAt is not null)
            .Select(f => new HeldEntry(f.Path, f.HeldAt!, f.Size, f.Sha256 ?? Fingerprint(f.HeldAt!))).ToList();
        if (held.Count == 0)
        {
            Forget(drive, result.BatchId);
            return true;
        }
        return Write(new HoldingManifest(HoldingManifest.CurrentVersion, result.BatchId, drive.TrimEnd('\\').ToUpperInvariant(), made, HoldingManifest.Held, held));
    }

    /// <summary>Every held batch in Cetox's own lists whose folder is on a drive connected now, oldest first. A batch
    /// whose drive letter changed is found on its new drive.</summary>
    public IReadOnlyList<HoldingManifest> Batches() =>
        Lists().Where(m => m.State == HoldingManifest.Held).Select(Locate).OfType<HoldingManifest>().OrderBy(m => m.Made).ToList();

    /// <summary>Cetox's own lists that are sound (a damaged one is skipped, never fatal, and left for people to see).</summary>
    private List<HoldingManifest> Lists()
    {
        var list = new List<HoldingManifest>();
        try
        {
            if (!Directory.Exists(_index)) return list;
            foreach (var file in Directory.GetFiles(_index, "*.json"))
                if (Read(file) is { } m && string.Equals(Path.GetFileName(file), m.BatchId + ".json", StringComparison.OrdinalIgnoreCase)) list.Add(m);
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
            return HoldingManifest.FromJson(File.ReadAllText(file));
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
            var moved = m with { Drive = drive.ToUpperInvariant(), Files = m.Files.Select(f => f with { Held = FileActions.HeldPath(drive, _sid, m.BatchId, f.Original) }).ToList() };
            Write(moved); // the drive letter changed: the list follows
            return moved;
        }
        return null;
    }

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
    public IReadOnlyList<FileResult> Restore(HoldingManifest batch, RestoreConflict conflict, IReadOnlySet<string>? only = null, IProgress<int>? progress = null)
    {
        if (Own(batch.BatchId) is not { State: HoldingManifest.Held } own || Locate(own) is not { } m)
            return Untouched(batch, Outcome.Failed, "Cetox could not find this batch in its holding area");
        if (!_log.Append(ActionLogFormat.Note("restore-started", m.BatchId, _clock(), m.Files.Select(f => f.Original))))
            return Untouched(m, Outcome.Stopped, "log");
        var results = new List<FileResult>();
        var stay = new List<HeldEntry>();
        foreach (var f in m.Files)
        {
            if (only is not null && !only.Contains(f.Original)) { stay.Add(f); continue; }
            var target = f.Original;
            if (File.Exists(target) || Directory.Exists(target))
            {
                if (conflict == RestoreConflict.Skip) { stay.Add(f); results.Add(new(f.Original, f.Size, Outcome.SkippedChanged, "a newer file has that name")); progress?.Report(results.Count); continue; }
                target = RestoreNames.Free(f.Original, p => File.Exists(p) || Directory.Exists(p));
            }
            if (f.Sha256 is null)
            {
                stay.Add(f);
                results.Add(new(f.Original, f.Size, Outcome.Failed, "Cetox has no fingerprint of this copy, so it does not put it back"));
                progress?.Report(results.Count);
                continue;
            }
            var held = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
            using var source = FileActions.Open(held, f.Size, null, read: true, out var fail, out var facts);
            var r = source is null ? fail : FileActions.MoveChecked(source, facts, target, Path.GetPathRoot(target)?.TrimEnd('\\') ?? target, f.Sha256);
            if (r.Kind == ActKind.Done) results.Add(new(f.Original, f.Size, Outcome.Done, target == f.Original ? null : "restored as " + Path.GetFileName(target), target));
            else
            {
                stay.Add(f);
                results.Add(new(f.Original, f.Size, r.Kind == ActKind.InUse ? Outcome.SkippedInUse : Outcome.Failed,
                    r.Kind == ActKind.Gone ? r.Reason ?? "the held copy is missing" : r.Reason));
            }
            progress?.Report(results.Count);
        }
        Keep(m, stay);
        _log.Append(ActionLogFormat.Reconciled(m.BatchId, results, _clock(), "restored"));
        return results;
    }

    /// <summary>Deletes the held copies of the given batches (the user clicked "Remove" or confirmed the expired list).
    /// A copy that is not there any more is reported as such; a copy that changed is left alone.</summary>
    public IReadOnlyList<FileResult> Remove(IEnumerable<HoldingManifest> batches, IProgress<int>? progress = null)
    {
        var results = new List<FileResult>();
        foreach (var batch in batches)
        {
            if (Own(batch.BatchId) is not { State: HoldingManifest.Held } own || Locate(own) is not { } m)
            {
                results.AddRange(Untouched(batch, Outcome.Failed, "Cetox could not find this batch in its holding area"));
                continue;
            }
            if (!_log.Append(ActionLogFormat.Note("remove-started", m.BatchId, _clock(), m.Files.Select(f => f.Original))))
            {
                results.AddRange(Untouched(m, Outcome.Stopped, "log"));
                continue;
            }
            var stay = new List<HeldEntry>();
            var mine = new List<FileResult>();
            foreach (var f in m.Files)
            {
                var path = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
                using var held = FileActions.Open(path, f.Size, null, read: false, out var fail, out _);
                var r = held is null ? fail : FileActions.DeleteOpened(held);
                if (r.Kind == ActKind.Done) mine.Add(new(f.Original, f.Size, Outcome.Done, "removed from the holding area"));
                else if (r.Kind == ActKind.Gone && r.Reason is null) mine.Add(new(f.Original, f.Size, Outcome.Done, "was already gone from the holding area"));
                else
                {
                    stay.Add(f);
                    mine.Add(new(f.Original, f.Size, r.Kind == ActKind.InUse ? Outcome.SkippedInUse : Outcome.Failed,
                        r.Kind == ActKind.Gone ? "the held copy changed since Cetox put it there; left alone" : r.Reason));
                }
                progress?.Report(results.Count + mine.Count);
            }
            Keep(m, stay);
            _log.Append(ActionLogFormat.Reconciled(m.BatchId, mine, _clock(), "removed from the holding area"));
            results.AddRange(mine);
        }
        return results;
    }

    /// <summary>The batch keeps the files still held; with none left, its folder and list go.</summary>
    private void Keep(HoldingManifest m, List<HeldEntry> stay)
    {
        if (stay.Count == 0) Forget(m.Drive, m.BatchId);
        else Write(m with { Files = stay });
    }

    /// <summary>
    /// At start, under the action lock: works out from the disk what happened when Cetox stopped in the middle (crash,
    /// power cut) of a batch, a restore or a removal, and when a batch's list could not be saved at its end. Lists are
    /// set right and a "reconciled" line written. Only Cetox's own partial copies are deleted, and only while the file
    /// they were copied from still exists. Returns what was found, for the user to see.
    /// </summary>
    public IReadOnlyList<(string Batch, IReadOnlyList<FileResult> Results)> Reconcile()
    {
        var found = new List<(string, IReadOnlyList<FileResult>)>();
        var lines = _log.ReadAll();
        var unfinished = ActionLogFormat.Unfinished(lines);
        foreach (var started in unfinished)
        {
            var drive = started.Drive;
            var holding = started.Way == RemoveWay.HoldingArea && drive is not null;
            var safe = holding && Check(drive!, _sid, create: false) is null;
            if (safe)
                foreach (var f in started.Files ?? [])
                    SettlePartial(FileActions.HeldPath(drive!, _sid, started.Batch, f.Path), f.Size, sourceExists: File.Exists(f.Path));
            var results = ActionLogFormat.Reconcile(started, File.Exists, p => holding ? FileActions.HeldPath(drive!, _sid, started.Batch, p) : null)
                .Select(r => r.HeldAt is { } h ? r with { Sha256 = Fingerprint(h) } : r).ToList();
            if (holding) Finish(new BatchResult(started.Batch, RemoveWay.HoldingArea, results, true, true), drive!, started.Time);
            _log.Append(ActionLogFormat.Reconciled(started.Batch, results, _clock(), "Cetox stopped during this batch; worked out from the disk"));
            found.Add((started.Batch, results));
        }
        // A batch that ended but whose list stayed "holding" (the list could not be saved at the end, review 0.5, 1).
        var open = unfinished.Select(u => u.Batch).ToHashSet(StringComparer.Ordinal);
        foreach (var m in Lists().Where(m => m.State == HoldingManifest.Holding && !open.Contains(m.BatchId)))
        {
            var results = m.Files.Select(f =>
            {
                var held = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
                return !File.Exists(f.Original) && File.Exists(held)
                    ? new FileResult(f.Original, f.Size, Outcome.Done, null, held, Fingerprint(held))
                    : new FileResult(f.Original, f.Size, Outcome.Stopped, File.Exists(f.Original) ? "not moved" : "not in the holding area");
            }).ToList();
            Finish(new BatchResult(m.BatchId, RemoveWay.HoldingArea, results, true, true), m.Drive, m.Made);
            _log.Append(ActionLogFormat.Reconciled(m.BatchId, results, _clock(), "the holding list was set right at start"));
            found.Add((m.BatchId, results));
        }
        foreach (var note in ActionLogFormat.UnfinishedNotes(lines, "restore-started").Concat(ActionLogFormat.UnfinishedNotes(lines, "remove-started")))
        {
            var restoring = note.Type == "restore-started";
            var results = new List<FileResult>();
            if (Own(note.Batch) is { } own && Locate(own) is { } m)
            {
                var named = (note.Files ?? []).Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var stay = new List<HeldEntry>();
                foreach (var f in m.Files)
                {
                    var held = FileActions.HeldPath(m.Drive, _sid, m.BatchId, f.Original);
                    var stillHeld = File.Exists(held);
                    if (restoring && named.Contains(f.Original)) SettleRestorePartials(f.Original, stillHeld);
                    if (stillHeld) stay.Add(f);
                    else if (named.Contains(f.Original)) results.Add(new(f.Original, f.Size, Outcome.Done, restoring ? "restored before Cetox stopped" : "removed before Cetox stopped"));
                }
                Keep(m, stay);
            }
            _log.Append(ActionLogFormat.Reconciled(note.Batch, results, _clock(),
                restoring ? "Cetox stopped during a restore; worked out from the disk" : "Cetox stopped during a removal; worked out from the disk"));
            if (results.Count > 0) found.Add((note.Batch, results));
        }
        return found;
    }

    /// <summary>A partial copy left in the holding folder: deleted while the original still exists; kept and named
    /// properly when the original is gone and the copy is complete (the rename did not reach the disk); otherwise left
    /// for the user to see.</summary>
    private static void SettlePartial(string held, long size, bool sourceExists)
    {
        var partial = held + ".cetox-partial";
        try
        {
            if (!File.Exists(partial) || IsLink(partial)) return;
            if (sourceExists) File.Delete(partial);
            else if (!File.Exists(held) && new FileInfo(partial).Length == size) File.Move(partial, held);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Partial copies a cut-off restore left next to the original: deleted only while the held copy still
    /// exists (then nothing was lost), and only names Cetox itself would have used for that file.</summary>
    private static void SettleRestorePartials(string original, bool heldExists)
    {
        if (!heldExists) return;
        try
        {
            var folder = Path.GetDirectoryName(original);
            if (folder is null || !Directory.Exists(folder)) return;
            foreach (var partial in Directory.EnumerateFiles(folder, "*.cetox-partial"))
            {
                var name = partial[..^".cetox-partial".Length];
                if (RestoreNames.IsNameFor(original, name) && !IsLink(partial)) File.Delete(partial);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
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
        var json = m.ToJson();
        var ok = Atomic(IndexPath(m.BatchId), json, tries: 3);
        if (ok && Check(m.Drive, _sid, create: false) is null) Atomic(Path.Join(Folder(m.Drive, m.BatchId), "manifest.json"), json, tries: 1);
        return ok;
    }

    private static bool Atomic(string path, string text, int tries)
    {
        for (var attempt = 1; ; attempt++)
        {
            var temp = path + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                {
                    stream.Write(Encoding.UTF8.GetBytes(text));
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

    /// <summary>Removes a batch's list and its folder once the folder holds no file but the copy for people. Links are
    /// never followed.</summary>
    private void Forget(string drive, string batchId)
    {
        var folder = Folder(drive, batchId);
        try
        {
            if (Directory.Exists(folder) && !IsLink(folder))
            {
                var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false };
                if (Directory.EnumerateFileSystemEntries(folder, "*", options).Any(e => IsLink(e) || (File.Exists(e) && !Path.GetFileName(e).StartsWith("manifest.json", StringComparison.OrdinalIgnoreCase))))
                    return; // a file is still there: the folder and the list stay
                Directory.Delete(folder, recursive: true);
            }
            File.Delete(IndexPath(batchId));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

/// <summary>The action log file, %LOCALAPPDATA%\Cetox\actions.log (per PC, Q37 A). Each line is flushed to the disk
/// before Append returns true. Past 20 MB it starts a new file and keeps one older one.</summary>
public sealed class ActionLogFile(string path) : IActionLog
{
    public const long Limit = 20L << 20;

    public string Path { get; } = path;

    public static ActionLogFile ForCurrentUser() =>
        new(System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "actions.log"));

    public bool Append(string line)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            if (File.Exists(Path) && new FileInfo(Path).Length > Limit && ActionLogFormat.Unfinished(ReadAll()).Count == 0)
                File.Move(Path, Path + ".1", overwrite: true);
            using var stream = new FileStream(Path, FileMode.Append, FileAccess.Write, FileShare.Read);
            var bytes = Encoding.UTF8.GetBytes(line.ReplaceLineEndings(" ") + "\n");
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public IReadOnlyList<string> ReadAll()
    {
        try
        {
            if (!File.Exists(Path)) return [];
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
