using System.Collections.Concurrent;

namespace Cetox.Core.Status;

/// <summary>
/// Reads Windows with a time limit: a reader that has not answered in time counts as "not known", so one stuck source (a
/// broken WMI, a hanging Windows Update service) never holds up a page. A reader that still hangs is not started a second
/// time: the next look waits for the same one (review R-11), so looking again never parks more threads.
/// </summary>
public sealed class LimitedReaders(TimeSpan limit)
{
    private readonly ConcurrentDictionary<string, Lazy<Task>> _running = new(StringComparer.Ordinal);

    public async Task<T> Read<T>(string name, Func<T> read, T unknown)
    {
        var mine = _running.GetOrAdd(name, _ => new Lazy<Task>(() => Task.Run(read)));
        var work = (Task<T>)mine.Value;
        if (await Task.WhenAny(work, Task.Delay(limit)).ConfigureAwait(false) != work)
        {
            Diagnostics.Diag.Problem("status", $"{name}: no answer in {limit.TotalSeconds:0} s");
            // When it does end, its answer is old: thrown away, so the next look reads anew. Its error counts as seen.
            _ = work.ContinueWith(t => { _ = t.Exception; _running.TryRemove(new(name, mine)); }, TaskScheduler.Default);
            return unknown;
        }
        _running.TryRemove(new KeyValuePair<string, Lazy<Task>>(name, mine)); // answered: the next look reads anew
        try { return await work.ConfigureAwait(false); }
        catch (Exception ex) // a reader that fails is "not known", never a crash
        {
            Diagnostics.Diag.Problem("status", name, ex);
            return unknown;
        }
    }

    /// <summary>One part of a reader: an unexpected error costs only this part, not the lines beside it.</summary>
    public static T Part<T>(string name, Func<T> read, T unknown)
    {
        try { return read(); }
        catch (Exception ex)
        {
            Diagnostics.Diag.Problem("status", name, ex);
            return unknown;
        }
    }
}
