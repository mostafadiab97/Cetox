using Cetox.Core.Reports;
using Cetox.Core.Space;

namespace Cetox.Core.Watch;

/// <summary>Free space of one drive on one day (the last reading of that day).</summary>
public sealed record DrivePoint(DateOnly Day, string Drive, long Free, long Total);

/// <summary>Folder sizes of one scan, kept small: folders of at least <see cref="SpaceHistory.SnapshotMin"/>, up to
/// <see cref="SpaceHistory.SnapshotDepth"/> levels below the scanned folder. Paths are relative to it.</summary>
public sealed record ScanSnapshot(string Root, DateTimeOffset Time, Dictionary<string, long> Folders)
{
    /// <summary>A folder that is not named was smaller than this, or not there. Up to 0.17.0 it was not written down: 50 MB.</summary>
    public long Min { get; init; } = SpaceHistory.SnapshotMinOld;
}

/// <summary>One folder that grew between two scans.</summary>
public sealed record Growth(string Path, long Before, long After)
{
    public long Delta => After - Before;

    /// <summary>The size before is not known exactly: it grew by <see cref="Delta"/> or a little more.</summary>
    public bool AtLeast { get; init; }
}

/// <summary>
/// Space history (FR-02, D-005): free space per drive per day, and folder sizes of past scans to show "what grew".
/// Kept on this PC only (%APPDATA%\Cetox\history.json); folder names never leave it except in a report the user copies.
/// </summary>
public sealed class SpaceHistory
{
    public const int FormatVersion = 1;
    /// <summary>Days with a reading that are kept of each drive.</summary>
    public const int DaysKept = 400;
    public const int ScansKeptPerRoot = 10;
    public const long SnapshotMin = 1L << 20;

    /// <summary>The limit up to 0.17.0, and of scans that no comparison needs any more.</summary>
    public const long SnapshotMinOld = 50L << 20;
    public const int SnapshotDepth = 3;

    /// <summary>A folder must grow at least this much to be listed.</summary>
    public const long GrowthMin = 100L << 20;

    /// <summary>Free space dropping this much within <see cref="DropWindow"/> is worth a look, before the drive is full.</summary>
    public const long DropWarn = 5L << 30;

    public static readonly TimeSpan DropWindow = TimeSpan.FromDays(7);

    public int Version { get; set; } = FormatVersion;
    public List<DrivePoint> Points { get; set; } = [];
    public List<ScanSnapshot> Scans { get; set; } = [];

    /// <summary>Memory in use, one entry per day (HWA-01).</summary>
    public List<Cetox.Core.Hardware.MemoryDay> Memory { get; set; } = [];

    /// <summary>Adds one measurement to today's average; nothing when memory could not be read.</summary>
    public void RecordMemory(MemoryFacts? memory, DateTimeOffset now)
    {
        if (memory is not { Total: > 0 } m || m.Available < 0 || m.Available > m.Total) return;
        var today = DateOnly.FromDateTime(now.DateTime); // the user's own clock
        Memory ??= [];
        var at = Memory.FindIndex(d => d is not null && d.Day == today && Cetox.Core.Hardware.HardwareAdvisor.SameMemory(d.Total, m.Total) && d.Measurements > 0);
        if (at < 0) Memory.Add(new(today, m.Total, 1, m.Used));
        else
        {
            var d = Memory[at];
            var n = d.Measurements + 1;
            Memory[at] = d with { Total = m.Total, Measurements = n, AverageUsed = d.AverageUsed + (m.Used - d.AverageUsed) / n };
        }
        Memory.RemoveAll(d => d is null);
        DropWrongDays(Memory, d => d.Day, today);
        Memory = Memory.OrderBy(d => d.Day).TakeLast(2 * Cetox.Core.Hardware.HardwareAdvisor.DaysLookedAt).ToList();
    }

    /// <summary>Days later than today: the clock was wrong, then or now. They go only when they are the exception (the clock ran
    /// ahead once, review R-14); when most days are later, the clock of now is the wrong one and they stay (review part 2, 4).</summary>
    private static void DropWrongDays<T>(List<T> list, Func<T, DateOnly> day, DateOnly today)
    {
        var later = list.Where(x => day(x) > today).Select(day).Distinct().Count();
        if (later <= list.Select(day).Distinct().Count(d => d < today)) list.RemoveAll(x => day(x) > today);
    }

    /// <summary>Records today's free space of each drive (replaces an earlier reading of the same day).</summary>
    public void Record(IEnumerable<DriveFacts> drives, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.LocalDateTime);
        foreach (var d in drives)
        {
            if (d.FreeBytes is not { } free || d.TotalBytes is not { } total) continue;
            Points.RemoveAll(p => p.Day == today && p.Drive.Equals(d.Name, StringComparison.OrdinalIgnoreCase));
            Points.Add(new DrivePoint(today, d.Name, free, total));
        }
        DropWrongDays(Points, p => p.Day, today);
        // The newest days by number, not by age: a clock years ahead for one day must not make all the others look old.
        Points = Points.GroupBy(p => p.Drive, StringComparer.OrdinalIgnoreCase)
            .SelectMany(d => d.OrderBy(p => p.Day).TakeLast(DaysKept)).OrderBy(p => p.Day).ToList();
    }

    /// <summary>Folders whose scans are kept; the oldest folder's scans go first.</summary>
    public const int RootsKept = 20;

    /// <summary>Folders scanned last whose small sub-folders are kept too.</summary>
    public const int RootsInDetail = 4;

    /// <summary>Keeps the folder sizes of a scan that ran to the end. A stopped scan would show false shrinking;
    /// unreadable folders are fine (they count 0 in every scan, so the difference stays honest; review 0.3, finding 1).</summary>
    public void Record(SpaceScanResult scan)
    {
        if (scan.Cancelled) return;
        Scans.Add(Snapshot(scan));
        var mine = Scans.Where(s => SameRoot(s.Root, scan.Root.FullPath)).OrderBy(s => s.Time).ToList();
        foreach (var old in mine.Take(Math.Max(0, mine.Count - ScansKeptPerRoot))) Scans.Remove(old);
        // Only the last two are compared: the small folders of the others go, and of folders not scanned lately, so the file stays small.
        var recent = Scans.GroupBy(s => s.Root.TrimEnd('\\'), StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Max(s => s.Time)).Take(RootsInDetail)
            .SelectMany(g => g.OrderBy(s => s.Time).TakeLast(2)).ToHashSet();
        foreach (var old in Scans.Where(s => s.Min < SnapshotMinOld && !recent.Contains(s)).ToList())
            Scans[Scans.IndexOf(old)] = old with { Min = SnapshotMinOld, Folders = old.Folders.Where(f => f.Value >= SnapshotMinOld).ToDictionary(StringComparer.OrdinalIgnoreCase) };
        var roots = Scans.GroupBy(s => s.Root.TrimEnd('\\'), StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Max(s => s.Time)).Skip(RootsKept).SelectMany(g => g).ToList();
        foreach (var old in roots) Scans.Remove(old);
    }

    public static ScanSnapshot Snapshot(SpaceScanResult scan)
    {
        var folders = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        void Visit(SpaceNode node, string rel, int depth)
        {
            foreach (var c in node.Children)
            {
                if (c.Size < SnapshotMin || c.IsLink) continue;
                var path = rel.Length == 0 ? c.Name : rel + "\\" + c.Name;
                folders[path] = c.Size;
                if (depth < SnapshotDepth) Visit(c, path, depth + 1);
            }
        }
        Visit(scan.Root, "", 1);
        return new ScanSnapshot(scan.Root.FullPath, scan.Finished, folders) { Min = SnapshotMin };
    }

    /// <summary>The scan of the same folder before the newest one, if any.</summary>
    public (ScanSnapshot Before, ScanSnapshot After)? LastTwo(string root)
    {
        var mine = Scans.Where(s => SameRoot(s.Root, root)).OrderBy(s => s.Time).ToList();
        return mine.Count < 2 ? null : (mine[^2], mine[^1]);
    }

    /// <summary>Folders that grew by at least <see cref="GrowthMin"/>, most first. A folder is left out when one of its
    /// subfolders explains most (80 %) of its growth, so the list points at the real place.</summary>
    public static IReadOnlyList<Growth> Grew(ScanSnapshot before, ScanSnapshot after)
    {
        var grew = after.Folders
            // A folder missing before was new or under the limit of that scan: it grew "at least" from there (SPC-03).
            .Select(kv => before.Folders.TryGetValue(kv.Key, out var b) ? new Growth(kv.Key, b, kv.Value)
                : new Growth(kv.Key, Math.Min(before.Min, kv.Value), kv.Value) { AtLeast = true })
            .Where(g => g.Delta >= GrowthMin)
            .ToList();
        return grew.Where(g => !grew.Any(c => c.Path.StartsWith(g.Path + "\\", StringComparison.OrdinalIgnoreCase) && c.Delta >= g.Delta * 0.8))
            .OrderByDescending(g => g.Delta).ToList();
    }

    /// <summary>The last <paramref name="days"/> days of one drive, oldest first (days without a reading are skipped).</summary>
    public IReadOnlyList<DrivePoint> Daily(string drive, int days, DateTimeOffset now)
    {
        var from = DateOnly.FromDateTime(now.LocalDateTime).AddDays(-days + 1);
        return Points.Where(p => p.Drive.Equals(drive, StringComparison.OrdinalIgnoreCase) && p.Day >= from).OrderBy(p => p.Day).ToList();
    }

    /// <summary>How much free space a drive lost over <see cref="DropWindow"/> (positive = less free now), or null
    /// without a reading that old.</summary>
    public long? Dropped(string drive, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.LocalDateTime);
        var points = Points.Where(p => p.Day <= today && p.Drive.Equals(drive, StringComparison.OrdinalIgnoreCase)).OrderBy(p => p.Day).ToList();
        if (points.Count < 2) return null;
        var since = DateOnly.FromDateTime(now.LocalDateTime).AddDays(-(int)DropWindow.TotalDays);
        var start = points.LastOrDefault(p => p.Day <= since) ?? (points[0].Day <= since.AddDays(2) ? points[0] : null);
        return start is null ? null : start.Free - points[^1].Free;
    }

    private static bool SameRoot(string a, string b) => a.TrimEnd('\\').Equals(b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
}

/// <summary>The user's warning level (FR-02: "warn early at a user-chosen level").</summary>
public static class SpaceWarning
{
    public const int DefaultPercent = 10;
    public static readonly int[] Choices = [5, 10, 15, 20, 25];

    public static bool IsBelow(DriveFacts d, int percent) => d.PercentFree is { } p && p < percent;

    /// <summary>Q61 A (D-066): 10 % of a 2 TB drive is still plenty, so opening at sign-in also needs less than this.</summary>
    public const long SignInBelow = 30L << 30;

    /// <summary>Below this a drive is short of space at any size.</summary>
    public const long SignInAlways = 5L << 30;

    /// <summary>"Remind me in 7 days".</summary>
    public const int QuietDays = 7;

    /// <summary>Whether the sign-in check opens Cetox for this drive (Q61 A).</summary>
    public static bool OpensAtSignIn(DriveFacts d, int percent, DateTimeOffset? quietUntil, DateTimeOffset now) =>
        !IsQuiet(quietUntil, now) && d.FreeBytes is { } free && (free < SignInAlways || (IsBelow(d, percent) && free < SignInBelow));

    /// <summary>Within the 7 days the user asked for. A date further away than that (the PC's clock was wrong when it was
    /// saved) does not count, so the check can never stay silent for years.</summary>
    public static bool IsQuiet(DateTimeOffset? until, DateTimeOffset now) => until is { } u && u > now && u - now <= TimeSpan.FromDays(QuietDays);
}

/// <summary>The line under the free-space chart (moved out of the Space page to be tested, review 0.4, finding 4).</summary>
public static class HistoryText
{
    /// <summary>"Today: … free" when there is a point for today (it is updated after every scan, 0.3.1 fix), and the
    /// note that the chart fills from the second day while there are fewer than two days.</summary>
    public static string Summary(TextSet t, IReadOnlyList<DrivePoint> days, DateOnly today)
    {
        var line = days.Count > 0 && days[^1].Day == today ? t.HistoryToday(SizeFormat.Bytes(days[^1].Free)) : "";
        return days.Count < 2 ? $"{line} {t.HistoryEmpty}".Trim() : line;
    }
}
