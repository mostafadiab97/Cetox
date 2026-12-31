namespace Cetox.Core;

/// <summary>
/// Passes a running count on at most every 100 ms, and the last one always (review P-04): a batch of 200,000 small files
/// must not send 200,000 messages to the window's thread. Used from one thread at a time.
/// </summary>
public sealed class Throttled(IProgress<int>? to, int last, Func<TimeSpan>? clock = null) : IProgress<int>
{
    public static readonly TimeSpan Every = TimeSpan.FromMilliseconds(100);

    private readonly Func<TimeSpan> _clock = clock ?? Watch();
    private TimeSpan? _said;

    public void Report(int value)
    {
        if (to is null) return;
        var now = _clock();
        if (value < last && _said is { } before && now - before < Every) return;
        _said = now;
        to.Report(value);
    }

    private static Func<TimeSpan> Watch()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        return () => watch.Elapsed;
    }
}
