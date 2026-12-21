using Cetox.Core.Actions;

namespace Cetox.Core.Cleanup;

/// <summary>Where Windows itself can do what Cetox does not (review F-01, D-059): a page or folder to open.</summary>
public enum WindowsWay { None, StorageSettings, RecycleBin, Downloads }

/// <summary>
/// The one door for "can this place be removed by Cetox, and if not, why" (review F-01, owner's decision D-059: the
/// words promise only what exists). Every place of the catalog is either removable through a review, or has a reason
/// shown on its row, and Windows' own way where there is one. A unit test holds every place to this.
/// </summary>
public static class CleanupWays
{
    /// <summary>Your files Cetox plans file by file (the review lists each one).</summary>
    public static bool YourFilesPlanned(CleanupLocation loc) =>
        loc.Scanner is CleanupCatalog.BigOldFiles or CleanupCatalog.Duplicates or CleanupCatalog.Leftovers;

    /// <summary>Cetox can remove this place after a review (the user ticks it).</summary>
    public static bool Removable(CleanupLocation loc) =>
        PlanBuilder.CanPlan(loc) || YourFilesPlanned(loc) || AdminCatalog.Has(loc.Id);

    /// <summary>For a place Cetox does not remove: the reason's key (a text in <see cref="TextSet.NoTickWhy"/>), or null
    /// for a place Cetox removes.</summary>
    public static string? WhyNot(CleanupLocation loc) => Removable(loc) ? null : loc.Id switch
    {
        CleanupCatalog.RecycleBin => "recycle-bin",
        CleanupCatalog.OldDownloads => "old-downloads",
        CleanupCatalog.OneDrive => "onedrive",
        "windows-old" => "windows-old",
        "hibernation-file" => "hibernation",
        _ => loc.Risk == CleanupRisk.CheckFirst ? "check-first" : "not-yet",
    };

    /// <summary>Windows' own way for a place Cetox does not remove.</summary>
    public static WindowsWay Way(CleanupLocation loc) => Removable(loc) ? WindowsWay.None : loc.Id switch
    {
        CleanupCatalog.RecycleBin => WindowsWay.RecycleBin,
        CleanupCatalog.OldDownloads => WindowsWay.Downloads,
        CleanupCatalog.OneDrive or "windows-old" => WindowsWay.StorageSettings,
        _ => WindowsWay.None,
    };
}
