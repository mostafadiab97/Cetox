namespace Cetox.Core.Actions;

/// <summary>
/// The words above and beside the ways on the review page. A message that changes what the user should do gets the
/// warning card (D-068: an icon and its own colours); an explanation stays ordinary text.
/// </summary>
public static class ReviewWords
{
    /// <summary>The holding area's line. "Frees no space" only when every ticked file really is on the holding drive;
    /// with nothing ticked it says only what the way does (inbox 77).</summary>
    public static string Holding(TextSet t, string drive, IReadOnlyList<PlannedFile> planned, int days)
    {
        if (planned.Count == 0) return t.WayHoldingEmpty(drive, days);
        // The drives that really get space: those of the planned files, but not the holding drive itself (review D-14).
        var freed = planned.Select(f => f.Path[..2].ToUpperInvariant()).Distinct()
            .Where(d => !string.Equals(d, drive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal);
        return t.WayHolding(drive, string.Join(", ", freed), days);
    }

    /// <summary>The warning card for the way chosen now; empty when there is nothing to warn about.</summary>
    public static string Warning(TextSet t, IReadOnlyList<DriveSpace> drives, IReadOnlyList<PlannedFile> planned, RemoveWay? way,
        string? holdingDrive, PreselectWhy? why, bool keptCopyTicked)
    {
        if (keptCopyTicked) return t.KeptCopyTicked;
        if (planned.Count == 0) return "";
        if (why == PreselectWhy.NothingFits && way is null) return t.WhyNothingFits;
        if (way == RemoveWay.RecycleBin && why == PreselectWhy.EncryptedSource && holdingDrive is not null) return t.WhyEncryptedSource(holdingDrive);
        if (way != RemoveWay.HoldingArea || holdingDrive is null) return "";
        return WayChooser.Encryption(drives, planned, holdingDrive) switch
        {
            EncryptionNotice.YourFiles => t.HoldingNotEncrypted(holdingDrive),
            EncryptionNotice.TemporaryFiles => t.HoldingTempNotEncrypted(holdingDrive),
            _ => "",
        };
    }
}
