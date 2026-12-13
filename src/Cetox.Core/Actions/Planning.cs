using Cetox.Core.Cleanup;

namespace Cetox.Core.Actions;

/// <summary>
/// Builds the review list: every file of the ticked places that would be touched, found the same way the Look measured
/// them (links and junctions not followed, cloud-only files skipped, age and name filters). Only places marked Safe can
/// be planned in 0.5 (Q34 A, D-040): anything else is refused, so a wrong tick box can never reach the runner.
/// </summary>
public static class PlanBuilder
{
    public static IReadOnlyList<PlannedFile> Files(IEnumerable<CleanupLocation> ticked, IReadOnlyDictionary<string, string> tokens,
        DateTimeOffset now, CancellationToken cancel = default, IReadOnlyCollection<string>? running = null)
    {
        var list = new List<PlannedFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var loc in ticked)
        {
            if (!CanPlan(loc)) throw new ArgumentException($"Place '{loc.Id}' cannot be cleaned in this version.", nameof(ticked));
            foreach (var pattern in loc.Paths)
                foreach (var folder in CleanupCatalog.Expand(pattern, tokens))
                {
                    if (File.Exists(folder)) continue; // Safe places are folders; a single named file is never planned
                    CleanupMeasurer.Walk(folder, loc.FilePattern, loc.OlderThan is { } age ? now - age : null, cancel,
                        (path, size, changed) => { if (seen.Add(path)) list.Add(new PlannedFile(path, size, changed, loc.Id, folder)); },
                        skipSubfolder: CleanupMeasurer.QuietRule(loc, now, running)); // the same rule as the measuring
                }
        }
        return list;
    }

    /// <summary>0.5 cleans only Safe catalog places with plain folders (no special reader such as the Recycle Bin).</summary>
    public static bool CanPlan(CleanupLocation loc) => loc.Risk == CleanupRisk.Safe && loc.Scanner is null;
}

/// <summary>A drive as the way chooser sees it.</summary>
/// <param name="Name">"D:"</param>
/// <param name="Fixed">A fixed disk (not removable, network, optical or RAM disk).</param>
/// <param name="CanHold">Cetox may create its holding folder at the drive's root.</param>
public sealed record DriveSpace(string Name, bool Fixed, bool Ready, long Free, bool CanHold);

public enum PreselectWhy
{
    /// <summary>A fixed drive other than the Windows drive has room: the holding area there (Q35 A).</summary>
    HoldingArea,
    /// <summary>No other fixed drive: the Recycle Bin, and the screen says why.</summary>
    NoOtherDrive,
    /// <summary>Other fixed drives, but none with room for the batch and the margin: the Recycle Bin, and why.</summary>
    OtherDrivesFull,
    /// <summary>Neither the holding area nor the Recycle Bin can take the batch: nothing is pre-selected (Q39 A, D-044).</summary>
    NothingFits,
}

public sealed record Preselection(RemoveWay? Way, string? HoldingDrive, PreselectWhy Why);

/// <summary>Which way is pre-selected on the review sheet (D-040 Q35 A, D-044 Q39 A). Permanent is never pre-selected.</summary>
public static class WayChooser
{
    /// <summary>Kept free on the holding drive after the batch, so that drive stays usable.</summary>
    public const long Margin = 1L << 30;

    /// <summary>The fixed drive other than the Windows drive with the most free space that keeps the margin, or null.</summary>
    public static string? HoldingDrive(IEnumerable<DriveSpace> drives, string windowsDrive, long batchBytes) =>
        Candidates(drives, windowsDrive).Where(d => d.Free - batchBytes >= Margin).OrderByDescending(d => d.Free)
            .Select(d => d.Name).FirstOrDefault();

    public static Preselection Preselect(IEnumerable<DriveSpace> drives, string windowsDrive, long batchBytes, bool recycleBinFits)
    {
        var list = drives.ToList();
        if (HoldingDrive(list, windowsDrive, batchBytes) is { } drive) return new(RemoveWay.HoldingArea, drive, PreselectWhy.HoldingArea);
        if (!recycleBinFits) return new(null, null, PreselectWhy.NothingFits);
        return new(RemoveWay.RecycleBin, null, Candidates(list, windowsDrive).Any() ? PreselectWhy.OtherDrivesFull : PreselectWhy.NoOtherDrive);
    }

    private static IEnumerable<DriveSpace> Candidates(IEnumerable<DriveSpace> drives, string windowsDrive) =>
        drives.Where(d => d.Fixed && d.Ready && d.CanHold && !string.Equals(d.Name.TrimEnd('\\'), windowsDrive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
}

/// <summary>A batch kept in the holding area.</summary>
public sealed record HeldBatch(string Id, string Drive, DateTimeOffset Made, long Bytes, int Files);

/// <summary>Batches are kept 7 days; when Cetox opens it lists the older ones and removes them only after one click
/// (Q36 A, D-040). Nothing is removed without that click, and the click removes exactly the listed batches.</summary>
public static class HoldingExpiry
{
    public const int DefaultDays = 7;
    public const int MinDays = 1, MaxDays = 90;

    public static int Days(int? setting) => setting is { } d && d >= MinDays && d <= MaxDays ? d : DefaultDays;

    public static IReadOnlyList<HeldBatch> Expired(IEnumerable<HeldBatch> batches, DateTimeOffset now, int days) =>
        batches.Where(b => now - b.Made >= TimeSpan.FromDays(days)).OrderBy(b => b.Made).ToList();
}
