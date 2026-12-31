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

    /// <summary>The note the helper writes before it calls Windows ("driver-remove", the intention).</summary>
    public const string Intention = "driver-remove";

    /// <summary>What the in-app log calls the closing line.</summary>
    public const string ClosingNote = "old drivers";

    /// <summary>The closing log line with every package's outcome (review D-07): "log every deletion" is met by what
    /// happened, not only by what was meant. Written by the window when the helper's result arrives, under the same
    /// batch as the intention, so the in-app log shows it.</summary>
    public static string Closing(string batch, IEnumerable<Outcome> outcomes, DateTimeOffset now) =>
        ActionLogFormat.Reconciled(batch, outcomes.Select(o => new FileResult(o.Inf, 0, o.Done ? Actions.Outcome.Done : Actions.Outcome.Failed, o.Why)).ToList(),
            now, ClosingNote);

    /// <summary>The result sheet's view of what the helper did: every planned package ends with one outcome, also one the
    /// helper did not speak of.</summary>
    public static BatchResult Result(CleanupPlan plan, IReadOnlyList<Outcome> outcomes, string? problem) => new(plan.Id, plan.Way,
        plan.Files.Select(f =>
        {
            var name = f.Path[(f.Path.LastIndexOf('\\') + 1)..];
            return outcomes.FirstOrDefault(o => o.Inf.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } o
                ? new FileResult(f.Path, f.Size, o.Done ? Actions.Outcome.Done : Actions.Outcome.Failed, o.Why)
                : new FileResult(f.Path, f.Size, Actions.Outcome.Failed, problem ?? Reasons.NoAnswerFor);
        }).ToList(), Started: true, LogComplete: true);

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
