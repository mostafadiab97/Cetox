using System.ComponentModel;
using System.Diagnostics;
using Cetox.Core.Processes;

namespace Cetox.Windows;

/// <summary>
/// Measures which programs use the most memory and processor right now: two samples of all processes, one second apart.
/// Read-only: it never touches another process. Processes that refuse to be read (some system processes without admin)
/// are counted with what can be read.
/// </summary>
public static class ProcessProbe
{
    public static Task<IReadOnlyList<AppUsage>> MeasureAsync(TimeSpan interval, CancellationToken cancel = default) =>
        ExamplePc.Active ? Task.FromResult(ExamplePc.Running) // website pictures (inbox 35)
            : Task.Run(() => Measure(interval, cancel), cancel); // off the window's thread, including the first sample

    private static async Task<IReadOnlyList<AppUsage>> Measure(TimeSpan interval, CancellationToken cancel)
    {
        var descriptions = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var before = Sample(descriptions);
        var watch = Stopwatch.StartNew();
        await Task.Delay(interval, cancel).ConfigureAwait(false);
        var after = Sample(descriptions);
        return AppUsageCalculator.Calculate(before, after, watch.Elapsed, Environment.ProcessorCount);
    }

    /// <summary>The names of programs running now (without ".exe"), for the temp folder rule (Q49 A).</summary>
    public static IReadOnlyCollection<string> RunningNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
            using (p)
                try { names.Add(p.ProcessName); } catch (InvalidOperationException) { }
        return names;
    }

    /// <summary>A main window in this user's session: the app can be asked to close like clicking its X.</summary>
    internal static bool HasWindow(Process p, int session)
    {
        try { return p.SessionId == session && p.MainWindowHandle != IntPtr.Zero; }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException) { return false; }
    }

    private static List<ProcessSample> Sample(Dictionary<string, string?> descriptions)
    {
        var list = new List<ProcessSample>();
        using var self = Process.GetCurrentProcess();
        var session = self.SessionId;
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    var name = p.ProcessName;
                    if (p.Id is 0 or 4) continue; // "Idle" and "System": not programs the user can act on
                    TimeSpan? cpu;
                    try { cpu = p.TotalProcessorTime; }
                    catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException) { cpu = null; }
                    if (!descriptions.TryGetValue(name, out var description))
                    {
                        description = Describe(p);
                        descriptions[name] = description;
                    }
                    var windowed = HasWindow(p, session);
                    list.Add(new ProcessSample(p.Id, name, p.PrivateMemorySize64, cpu, description, windowed,
                        windowed ? FileFacts.ProcessImagePath(p.Id) : null));
                }
                catch (InvalidOperationException)
                {
                    // The process ended while it was read.
                }
            }
        }
        return list;
    }

    private static string? Describe(Process p)
    {
        try
        {
            var file = FileFacts.ProcessImagePath(p.Id);
            if (file is null || FileFacts.IsCloudOnly(file)) return null;
            var d = FileVersionInfo.GetVersionInfo(file).FileDescription;
            return string.IsNullOrWhiteSpace(d) ? null : d.Trim();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
