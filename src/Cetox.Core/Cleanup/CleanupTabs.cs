namespace Cetox.Core.Cleanup;

/// <summary>The four categories of Clean up, shown as tabs (D-084, LOK-13).</summary>
public static class CleanupTabs
{
    public static readonly IReadOnlyList<CleanupRisk> Order = [CleanupRisk.Safe, CleanupRisk.CheckFirst, CleanupRisk.YourFiles, CleanupRisk.AdminOnly];

    /// <summary>The category open after a look: the first one that holds something; Safe when none does.</summary>
    public static CleanupRisk OpenAfterLook(IReadOnlyList<CleanupItem> items) =>
        Order.FirstOrDefault(risk => items.Any(i => i.Location.Risk == risk && !i.IsEmpty), CleanupRisk.Safe);
}
