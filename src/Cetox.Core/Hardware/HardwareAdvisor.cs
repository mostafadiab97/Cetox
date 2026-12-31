using Cetox.Core.Reports;
using Cetox.Core.Status;

namespace Cetox.Core.Hardware;

/// <summary>How much memory was in use on one day, measured while Cetox was open or by the sign-in check.</summary>
/// <param name="Total">Installed memory in bytes on that day.</param>
/// <param name="Measurements">How many times it was measured that day.</param>
/// <param name="AverageUsed">The average of those measurements in bytes.</param>
public sealed record MemoryDay(DateOnly Day, long Total, int Measurements, long AverageUsed);

public enum AdviceKind
{
    /// <summary>A value this advice needs could not be read: no advice (HWA-04).</summary>
    CouldNotRead,

    /// <summary>Too few days measured for any advice about memory (HWA-02).</summary>
    NotEnoughMeasured,

    MemoryEnough,
    MoreMemory,
    DriveFine,

    /// <summary>Windows reports the drive as failing or worn: save the files, then replace it.</summary>
    ReplaceDrive,

    /// <summary>Windows runs from a hard disk: an SSD would make the PC faster.</summary>
    FasterDrive,

    /// <summary>The drive is nearly full, which slows it down: free space first, no new hardware.</summary>
    DriveFull,
}

/// <summary>One piece of advice; <see cref="Text"/> holds the reason with its numbers.</summary>
public sealed record Advice(AdviceKind Kind, string Title, string Text);

/// <param name="Letters">Its drive letters, "C:" or "C: and D:"; never the maker's name.</param>
/// <param name="Type">"SSD" or "HDD"; null when Windows does not say.</param>
/// <param name="Fullest">The letter <paramref name="PercentFree"/> belongs to, when the drive has several.</param>
/// <param name="PercentFree">Free space of its fullest drive letter in per cent; null when it could not be read.</param>
public sealed record DriveForAdvice(string Letters, string? Type, DiskHealth Health, double? PercentFree, bool HoldsWindows, string? Fullest = null);

/// <summary>Honest hardware advice (FR-07, HWA): only from what was measured or read, always with the reason.</summary>
public static class HardwareAdvisor
{
    /// <summary>Different days that must be measured before Cetox says anything about memory.</summary>
    public const int DaysNeeded = 5;

    /// <summary>Only the days of this last stretch count.</summary>
    public const int DaysLookedAt = 30;

    /// <summary>A day is tight when at least this share of the memory was in use on average.</summary>
    public const double TightShare = 0.85;

    /// <summary>More memory is advised when at least this share of the measured days was tight.</summary>
    public const double TightDays = 0.5;

    /// <summary>A drive with less free than this many per cent is nearly full.</summary>
    public const double FullBelow = 10;

    /// <param name="days">The measured days, in any order; days with another amount of installed memory than now do not count.</param>
    /// <param name="now">Memory as read now; null when it could not be read.</param>
    public static Advice Memory(TextSet t, IReadOnlyList<MemoryDay> days, MemoryFacts? now, DateOnly today)
    {
        if (now is not { Total: > 0 } m) return new(AdviceKind.CouldNotRead, t.AdviceMemoryTitle, t.AdviceMemoryNotRead);
        var measured = days.Where(d => d is not null && d.Measurements > 0 && d.Total > 0 && d.AverageUsed > 0 && d.AverageUsed <= d.Total && SameMemory(d.Total, m.Total)
                && d.Day <= today && d.Day > today.AddDays(-DaysLookedAt))
            .GroupBy(d => d.Day).Select(g => g.OrderByDescending(d => d.Measurements).First()).ToList();
        if (measured.Count < DaysNeeded)
            return new(AdviceKind.NotEnoughMeasured, t.AdviceMemoryTitle, t.AdviceNotEnoughMeasured(measured.Count, DaysNeeded));
        var tight = measured.Count(d => d.AverageUsed >= d.Total * TightShare);
        var size = SizeFormat.Bytes(m.Total);
        return tight >= measured.Count * TightDays
            ? new(AdviceKind.MoreMemory, t.AdviceMoreMemoryTitle, t.AdviceMoreMemory(tight, measured.Count, size))
            : new(AdviceKind.MemoryEnough, t.AdviceMemoryEnoughTitle, t.AdviceMemoryEnough(tight, measured.Count, size));
    }

    /// <summary>How the advice is shown: the same four states as the checks of the Windows status page.</summary>
    public static CheckState State(AdviceKind kind) => kind switch
    {
        AdviceKind.MemoryEnough or AdviceKind.DriveFine => CheckState.Fine,
        AdviceKind.ReplaceDrive => CheckState.Problem,
        AdviceKind.CouldNotRead or AdviceKind.NotEnoughMeasured => CheckState.Unknown,
        _ => CheckState.Attention,
    };

    /// <summary>The same installed memory: Windows' figure moves by some megabytes with firmware and graphics settings.</summary>
    public static bool SameMemory(long a, long b) => Math.Abs(a - b) <= Math.Max(a, b) / 50;


    /// <summary>Advice about one built-in drive, most important first; one <see cref="AdviceKind.DriveFine"/> when there is none.</summary>
    public static IReadOnlyList<Advice> Drive(TextSet t, DriveForAdvice drive)
    {
        var on = drive.Letters;
        var list = new List<Advice>();
        double? free = drive.PercentFree is >= 0 and <= 100 ? drive.PercentFree : null; // anything else was not read (NaN too)
        if (drive.Health is DiskHealth.Unhealthy or DiskHealth.Warning) list.Add(new(AdviceKind.ReplaceDrive, t.AdviceReplaceTitle(on), t.AdviceReplace));
        if (free < FullBelow) list.Add(new(AdviceKind.DriveFull, t.AdviceFullTitle(drive.Fullest ?? on), t.AdviceFull(free.Value)));
        if (drive is { Type: "HDD", HoldsWindows: true }) list.Add(new(AdviceKind.FasterDrive, t.AdviceFasterTitle(on), t.AdviceFaster));
        // Each advice needs only its own value; what could not be read is said, and never taken for good (HWA-04, STA-01).
        var unread = new List<string>();
        if (drive.Health == DiskHealth.Unknown) unread.Add(t.AdviceHealthWord);
        if (free is null) unread.Add(t.AdviceFreeWord);
        if (drive.HoldsWindows && drive.Type is not ("SSD" or "HDD")) unread.Add(t.AdviceTypeWord);
        if (unread.Count > 0) list.Add(new(AdviceKind.CouldNotRead, t.AdviceDriveTitle(on), t.AdviceDriveNotRead(string.Join(", ", unread))));
        if (list.Count == 0) list.Add(new(AdviceKind.DriveFine, t.AdviceDriveFineTitle(on), t.AdviceDriveFine(drive.Type ?? "", free!.Value)));
        return list;
    }

    /// <summary>The built-in drives with their letters. A letter whose disk Windows did not name is kept with nothing known,
    /// so the page says "could not be read" instead of leaving it out; disks on USB or cards are left out.</summary>
    /// <param name="diskOf">Drive letter ("C:") to Windows' disk number.</param>
    public static IReadOnlyList<DriveForAdvice> Drives(TextSet t, IReadOnlyList<DriveFacts> letters, IReadOnlyList<DiskFacts> disks, IReadOnlyDictionary<string, int> diskOf, string windowsDrive)
    {
        var list = new List<DriveForAdvice>();
        // Letters with a known disk share its line; each letter without one stands alone (key: the letter itself).
        foreach (var group in letters.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .GroupBy(d => diskOf.TryGetValue(d.Name, out var n) && disks.Any(x => x.Number == n) ? $"{n}" : d.Name))
        {
            var disk = diskOf.TryGetValue(group.First().Name, out var number) ? disks.FirstOrDefault(x => x.Number == number) : null;
            if (disk is { Removable: true }) continue;
            var free = group.Select(d => d.PercentFree).ToList();
            // The fullest letter counts; one that could not be read hides nothing when another is already nearly full.
            var least = free.Min();
            if (free.Contains(null) && !(least < FullBelow)) least = null;
            list.Add(new(t.JoinLetters(group.Select(d => d.Name).ToList()), disk?.MediaType, disk?.Health ?? DiskHealth.Unknown, least,
                group.Any(d => d.Name.Equals(windowsDrive, StringComparison.OrdinalIgnoreCase)), group.MinBy(d => d.PercentFree ?? 101)!.Name));
        }
        return list;
    }

    /// <summary>All advice, memory first, then each drive (the one with Windows first).</summary>
    public static IReadOnlyList<Advice> All(TextSet t, IReadOnlyList<MemoryDay> days, MemoryFacts? now, DateOnly today, IReadOnlyList<DriveForAdvice>? drives) =>
        [Memory(t, days, now, today), .. drives is not { Count: > 0 } ? [new Advice(AdviceKind.CouldNotRead, t.AdviceDrivesTitle, t.AdviceDrivesNotRead)]
            : drives.OrderByDescending(d => d.HoldsWindows).ThenBy(d => d.Letters, StringComparer.OrdinalIgnoreCase).SelectMany(d => Drive(t, d))];

}
