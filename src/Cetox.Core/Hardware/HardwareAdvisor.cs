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
/// <param name="PercentFree">Free space of its fullest drive letter in per cent; null when it could not be read.</param>
public sealed record DriveForAdvice(string Letters, string? Type, DiskHealth Health, double? PercentFree, bool HoldsWindows);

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
    public static Advice Memory(TextSet t, IReadOnlyList<MemoryDay> days, MemoryFacts? now, DateOnly today) => throw new NotImplementedException();

    /// <summary>Advice about one built-in drive, most important first; one <see cref="AdviceKind.DriveFine"/> when there is none.</summary>
    public static IReadOnlyList<Advice> Drive(TextSet t, DriveForAdvice drive) => throw new NotImplementedException();
}
