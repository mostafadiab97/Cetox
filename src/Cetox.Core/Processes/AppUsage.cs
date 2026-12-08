namespace Cetox.Core.Processes;

/// <summary>One running process, sampled twice to measure processor use between the two samples.</summary>
public sealed record ProcessSample(int Id, string Name, long PrivateBytes, TimeSpan? CpuTime, string? Description);

/// <summary>All processes of one program together (a browser runs dozens).</summary>
public sealed record AppUsage(string Name, string? Description, int ProcessCount, long PrivateBytes, double CpuPercent, bool CpuUnknown);

public static class AppUsageCalculator
{
    /// <summary>
    /// Groups processes by name and works out processor use as a share of the whole PC (all cores = 100%), from two samples
    /// taken <paramref name="interval"/> apart. A process whose processor time cannot be read (some system processes,
    /// without admin) counts as "unknown", never as 0.
    /// </summary>
    public static IReadOnlyList<AppUsage> Calculate(IReadOnlyList<ProcessSample> before, IReadOnlyList<ProcessSample> after, TimeSpan interval, int processorCount)
    {
        if (interval <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(interval));
        if (processorCount < 1) throw new ArgumentOutOfRangeException(nameof(processorCount));
        var first = before.Where(p => p.CpuTime is not null).GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First().CpuTime!.Value);
        var budget = interval.TotalMilliseconds * processorCount;

        return after
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                double cpuMs = 0;
                var unknown = false;
                foreach (var p in g)
                {
                    if (p.CpuTime is { } t && first.TryGetValue(p.Id, out var t0)) cpuMs += Math.Max(0, (t - t0).TotalMilliseconds);
                    else if (p.CpuTime is null) unknown = true;
                    // A process that started between the samples has no first sample: its share is left out.
                }
                var description = g.Select(p => p.Description).FirstOrDefault(d => !string.IsNullOrWhiteSpace(d));
                return new AppUsage(g.Key, description, g.Count(), g.Sum(p => p.PrivateBytes), Math.Min(100, 100 * cpuMs / budget), unknown && cpuMs == 0);
            })
            .OrderByDescending(a => a.PrivateBytes)
            .ToList();
    }
}
