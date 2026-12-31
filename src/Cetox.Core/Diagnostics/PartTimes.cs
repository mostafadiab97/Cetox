using System.Diagnostics;

namespace Cetox.Core.Diagnostics;

/// <summary>
/// Where the time of a batch goes (inbox 106): the owner's PC needed 30 seconds for 290 small files, the build machine
/// far less. The parts of the work (opening, copying, Windows' Recycle Bin, …) add up their time here, and one line in the
/// diagnostic log names them. Measured on the thread that does the work; without a <see cref="Start"/> it costs nothing.
/// </summary>
public sealed class PartTimes
{
    [ThreadStatic]
    private static PartTimes? _now;

    private readonly Dictionary<string, (long Ticks, int Count)> _parts = new(StringComparer.Ordinal);
    private readonly long _started = Stopwatch.GetTimestamp();

    /// <summary>Parts on this thread are added up here from now on.</summary>
    public static PartTimes Start() => _now = new PartTimes();

    /// <summary>The time until the result is disposed belongs to <paramref name="part"/>.</summary>
    public static Part Time(string part) => new(_now, part, Stopwatch.GetTimestamp());

    /// <summary>Ends the measuring: "total 1,234 ms: copy 800 ms (290x), …", the longest part first.</summary>
    public string Finish()
    {
        if (ReferenceEquals(_now, this)) _now = null;
        static string Ms(long ticks) => string.Create(Texts.EnglishFormat, $"{Stopwatch.GetElapsedTime(0, ticks).TotalMilliseconds:N0} ms");
        return $"total {Ms(Stopwatch.GetTimestamp() - _started)}: " + (_parts.Count == 0 ? "nothing measured"
            : string.Join(", ", _parts.OrderByDescending(p => p.Value.Ticks).Select(p => $"{p.Key} {Ms(p.Value.Ticks)} ({p.Value.Count}x)")));
    }

    public readonly struct Part(PartTimes? times, string name, long start) : IDisposable
    {
        public void Dispose()
        {
            if (times is null) return;
            var (ticks, count) = times._parts.GetValueOrDefault(name);
            times._parts[name] = (ticks + Stopwatch.GetTimestamp() - start, count + 1);
        }
    }
}
