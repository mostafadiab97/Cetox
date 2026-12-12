using System.Text;
using Cetox.Core.Actions;

namespace Cetox.Windows;

/// <summary>
/// The holding area on disk (Q35 A, Q36 A): "X:\Cetox Holding\&lt;batch&gt;\manifest.json" and "files\…" on fixed drives
/// other than the Windows drive. Manifests are written atomically (temporary file, flush, rename), like the settings.
/// Restoring moves each file back with the same copy-check-delete as holding; removing deletes Cetox's own held copies
/// and is logged like any action. Nothing here runs without the user's click.
/// </summary>
public sealed class HoldingStore(IActionLog log, Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.Now);

    public static string Root(string drive) => Path.Join(drive.TrimEnd('\\') + "\\", FileActions.HoldingFolderName);

    public static string BatchFolder(string drive, string batchId) => Path.Join(Root(drive), batchId);

    private static string ManifestPath(string drive, string batchId) => Path.Join(BatchFolder(drive, batchId), "manifest.json");

    /// <summary>Whether Cetox may keep files on this drive: its holding folder exists and takes a file, or can be made
    /// (a folder made only to check is removed again).</summary>
    public static bool CanHold(string drive)
    {
        var root = Root(drive);
        var made = false;
        try
        {
            if (!Directory.Exists(root)) { Directory.CreateDirectory(root); made = true; }
            var probe = Path.Join(root, ".cetox-probe-" + Guid.NewGuid().ToString("N")[..8]);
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
            if (made) try { Directory.Delete(root); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Before the first file of a holding batch: the manifest with every planned file. False: do not start.</summary>
    public bool Begin(CleanupPlan plan)
    {
        if (plan.HoldingDrive is not { } drive) return false;
        var m = new HoldingManifest(HoldingManifest.CurrentVersion, plan.Id, drive, plan.Made, HoldingManifest.Holding,
            plan.Files.Select(f => new HeldEntry(f.Path, FileActions.HeldPath(drive, plan.Id, f.Path), f.Size)).ToList());
        return Write(m);
    }

    /// <summary>After the batch: the manifest lists only the files really held. A batch that held nothing is removed.</summary>
    public bool Finish(BatchResult result, string drive, DateTimeOffset made)
    {
        var held = result.Files.Where(f => f.Outcome == Outcome.Done && f.HeldAt is not null).Select(f => new HeldEntry(f.Path, f.HeldAt!, f.Size)).ToList();
        if (held.Count == 0)
        {
            TryDeleteFolder(BatchFolder(drive, result.BatchId));
            return true;
        }
        return Write(new HoldingManifest(HoldingManifest.CurrentVersion, result.BatchId, drive, made, HoldingManifest.Held, held));
    }

    /// <summary>Every batch in a holding area on any drive that is connected now, oldest first.</summary>
    public IReadOnlyList<HoldingManifest> Batches()
    {
        var list = new List<HoldingManifest>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (!d.IsReady || !Directory.Exists(Root(d.Name))) continue;
                foreach (var folder in Directory.GetDirectories(Root(d.Name)))
                {
                    var file = Path.Join(folder, "manifest.json");
                    if (!File.Exists(file)) continue;
                    if (HoldingManifest.FromJson(File.ReadAllText(file)) is { State: HoldingManifest.Held } m) list.Add(m);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // a drive Cetox cannot read: skipped
        }
        return list.OrderBy(m => m.Made).ToList();
    }

    /// <summary>Moves a batch's files back. Each file ends with one result; files not restored stay held and listed.</summary>
    public IReadOnlyList<FileResult> Restore(HoldingManifest batch, RestoreConflict conflict, IReadOnlySet<string>? only = null, IProgress<int>? progress = null)
    {
        var results = new List<FileResult>();
        var stay = new List<HeldEntry>();
        log.Append(ActionLogFormat.Note("restore-started", batch.BatchId, _clock(), batch.Files.Select(f => f.Original)));
        foreach (var f in batch.Files)
        {
            if (only is not null && !only.Contains(f.Original)) { stay.Add(f); continue; }
            var target = f.Original;
            if (File.Exists(target) || Directory.Exists(target))
            {
                if (conflict == RestoreConflict.Skip) { stay.Add(f); results.Add(new(f.Original, f.Size, Outcome.SkippedChanged, "a newer file has that name")); continue; }
                target = RestoreNames.Free(f.Original, p => File.Exists(p) || Directory.Exists(p));
            }
            using var source = FileActions.Open(f.Held, f.Size, null, read: true, out var fail, out var facts);
            var r = source is null ? fail : FileActions.MoveChecked(source, facts, target, Path.GetPathRoot(target)?.TrimEnd('\\') ?? target);
            if (r.Kind == ActKind.Done) results.Add(new(f.Original, f.Size, Outcome.Done, target == f.Original ? null : "restored as " + Path.GetFileName(target), target));
            else
            {
                stay.Add(f);
                results.Add(new(f.Original, f.Size, r.Kind == ActKind.InUse ? Outcome.SkippedInUse : Outcome.Failed, r.Reason));
            }
            progress?.Report(results.Count);
        }
        if (stay.Count == 0) TryDeleteFolder(BatchFolder(batch.Drive, batch.BatchId));
        else Write(batch with { Files = stay });
        log.Append(ActionLogFormat.Reconciled(batch.BatchId, results, _clock(), "restored"));
        return results;
    }

    /// <summary>Deletes the held copies of the given batches (the user clicked "Remove" or confirmed the expired list).</summary>
    public IReadOnlyList<FileResult> Remove(IEnumerable<HoldingManifest> batches, IProgress<int>? progress = null)
    {
        var results = new List<FileResult>();
        foreach (var batch in batches)
        {
            log.Append(ActionLogFormat.Note("remove-started", batch.BatchId, _clock(), batch.Files.Select(f => f.Held)));
            var stay = new List<HeldEntry>();
            var mine = new List<FileResult>();
            foreach (var f in batch.Files)
            {
                using var held = FileActions.Open(f.Held, f.Size, null, read: false, out var fail, out _);
                var r = held is null ? fail : FileActions.DeleteOpened(held);
                if (r.Kind == ActKind.Done || r.Kind == ActKind.Gone) mine.Add(new(f.Original, f.Size, Outcome.Done, "removed from the holding area"));
                else { stay.Add(f); mine.Add(new(f.Original, f.Size, r.Kind == ActKind.InUse ? Outcome.SkippedInUse : Outcome.Failed, r.Reason)); }
                progress?.Report(results.Count + mine.Count);
            }
            if (stay.Count == 0) TryDeleteFolder(BatchFolder(batch.Drive, batch.BatchId));
            else Write(batch with { Files = stay });
            log.Append(ActionLogFormat.Reconciled(batch.BatchId, mine, _clock(), "removed from the holding area"));
            results.AddRange(mine);
        }
        return results;
    }

    /// <summary>At start: batches that Cetox stopped in the middle of (crash, power cut) are worked out from the disk,
    /// their manifests set right and a "reconciled" line written. Returns what was found, for the user to see.</summary>
    public IReadOnlyList<(string Batch, IReadOnlyList<FileResult> Results)> Reconcile()
    {
        var found = new List<(string, IReadOnlyList<FileResult>)>();
        foreach (var started in ActionLogFormat.Unfinished(log.ReadAll()))
        {
            var drive = started.Drive;
            if (started.Way == RemoveWay.HoldingArea && drive is not null)
                foreach (var partial in SafeFiles(BatchFolder(drive, started.Batch), "*.cetox-partial"))
                    try { File.Delete(partial); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            var results = ActionLogFormat.Reconcile(started, p => File.Exists(p),
                p => drive is null ? null : FileActions.HeldPath(drive, started.Batch, p));
            if (started.Way == RemoveWay.HoldingArea && drive is not null)
                Finish(new BatchResult(started.Batch, RemoveWay.HoldingArea, results, true, true), drive, started.Time);
            log.Append(ActionLogFormat.Reconciled(started.Batch, results, _clock(), "Cetox stopped during this batch; worked out from the disk"));
            found.Add((started.Batch, results));
        }
        return found;
    }

    private bool Write(HoldingManifest m)
    {
        var path = ManifestPath(m.Drive, m.BatchId);
        var temp = path + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (File.Exists(path) && HoldingManifest.FromJson(File.ReadAllText(path)) is null)
                File.Move(path, path + ".broken-" + _clock().UtcDateTime.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture));
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                var bytes = Encoding.UTF8.GetBytes(m.ToJson());
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    private static IEnumerable<string> SafeFiles(string folder, string pattern)
    {
        try { return Directory.Exists(folder) ? Directory.GetFiles(folder, pattern, SearchOption.AllDirectories) : []; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    /// <summary>Removes a batch folder that no longer holds any file (only empty folders and the manifest).</summary>
    private static void TryDeleteFolder(string folder)
    {
        try
        {
            if (!Directory.Exists(folder)) return;
            if (Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any(f => !f.EndsWith("manifest.json", StringComparison.OrdinalIgnoreCase))) return;
            Directory.Delete(folder, recursive: true);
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
