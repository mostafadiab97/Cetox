namespace Cetox.Core.Actions;

/// <summary>One driver package in Windows' driver store (0.9 plan section 6).</summary>
/// <param name="Inf">The published name ("oem12.inf").</param>
/// <param name="Original">The package's own INF name ("nvlddmkm.inf"), shared by all its versions.</param>
public sealed record DriverPackage(string Inf, string Original, string Provider, string Class, DateTime Date, Version Version, long Size);

/// <summary>
/// Old drivers: packages that a newer package of the same driver (same original name, provider and class) has
/// replaced, and that no device uses, present or not. Windows keeps the newest; removing an old one is done with
/// Windows' documented DiUninstallDriver, one package at a time, each ticked by the user.
/// </summary>
public static class OldDrivers
{
    public const string PlaceId = "old-drivers";

    /// <summary>What the helper did with one package.</summary>
    public sealed record Outcome(string Inf, bool Done, string? Why, bool NeedsRestart);

    public static IReadOnlyList<DriverPackage> Candidates(IEnumerable<DriverPackage> packages, IReadOnlyCollection<string> inUse)
    {
        var used = new HashSet<string>(inUse, StringComparer.OrdinalIgnoreCase);
        var list = new List<DriverPackage>();
        foreach (var group in packages.GroupBy(p => (p.Original.ToLowerInvariant(), p.Provider.ToLowerInvariant(), p.Class.ToLowerInvariant())))
        {
            var ordered = group.OrderByDescending(p => p.Date).ThenByDescending(p => p.Version).ToList();
            if (ordered.Count < 2) continue;
            // Never the newest, and never one a device uses (a device may stay on an older version on purpose).
            list.AddRange(ordered.Skip(1).Where(p => !used.Contains(p.Inf) && !(p.Date == ordered[0].Date && p.Version == ordered[0].Version)));
        }
        return list.OrderByDescending(p => p.Size).ToList();
    }

    /// <summary>"oem12.inf" and nothing else: the only form the helper accepts.</summary>
    public static bool IsPublishedName(string inf) =>
        System.Text.RegularExpressions.Regex.IsMatch(inf, "^oem[0-9]{1,5}\\.inf$", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
}
