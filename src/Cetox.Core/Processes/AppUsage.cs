namespace Cetox.Core.Processes;

/// <summary>One running process, sampled twice to measure processor use between the two samples.</summary>
/// <param name="HasWindow">The process shows a main window in this user's session (it can be asked to close).</param>
/// <param name="ProgramPath">Its program file, read only for windowed processes (for "Start again").</param>
public sealed record ProcessSample(int Id, string Name, long PrivateBytes, TimeSpan? CpuTime, string? Description, bool HasWindow = false, string? ProgramPath = null);

/// <summary>All processes of one program together (a browser runs dozens).</summary>
/// <param name="HasWindow">At least one of its processes shows a window: Cetox can ask it to close (Q44 A).</param>
public sealed record AppUsage(string Name, string? Description, int ProcessCount, long PrivateBytes, double CpuPercent, bool CpuUnknown,
    bool HasWindow = false, string? ProgramPath = null)
{
    /// <summary>Whether Cetox offers "Close": a window, and not part of Windows' own shell or Cetox itself.</summary>
    public bool Closable => HasWindow && !AppCloseRules.NeverClose(Name);
}

/// <summary>
/// Closing heavy apps (FR-14, Q44 A, D-052): only the normal way, as if the user clicked the app's X, so it can save or
/// ask. An app is never ended by force. Windows' own shell is never offered: closing its window would close the
/// taskbar or ask to shut down Windows.
/// </summary>
public static class AppCloseRules
{
    private static readonly HashSet<string> Shell = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "dwm", "sihost", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "SearchApp",
        "TextInputHost", "ApplicationFrameHost", "LockApp", "ctfmon", "winlogon", "csrss", "SystemSettings",
        "Cetox",
    };

    public static bool NeverClose(string processName) => Shell.Contains(processName);

    /// <summary>Programs "Start again" never starts (antivirus-safe behaviour L-01): command shells and script hosts.</summary>
    public static bool NeverStart(string path)
    {
        var file = path.Replace('/', '\\');
        file = file[(file.LastIndexOf('\\') + 1)..];
        return file.ToLowerInvariant() is "cmd.exe" or "powershell.exe" or "pwsh.exe" or "wscript.exe" or "cscript.exe" or "mshta.exe" or "rundll32.exe" or "regsvr32.exe"
            || !file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
    }
}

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
                var windowed = g.FirstOrDefault(p => p.HasWindow);
                return new AppUsage(g.Key, description, g.Count(), g.Sum(p => p.PrivateBytes), Math.Min(100, 100 * cpuMs / budget), unknown && cpuMs == 0,
                    windowed is not null, windowed?.ProgramPath);
            })
            .OrderByDescending(a => a.PrivateBytes)
            .ToList();
    }
}
