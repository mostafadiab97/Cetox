using System.Diagnostics;
using System.Text;
using Cetox.Core;
using Cetox.Core.Actions;
using Cetox.Core.Diagnostics;

namespace Cetox.Windows;

/// <summary>
/// The action log file, %LOCALAPPDATA%\Cetox\actions.log (per PC, Q37 A). Each line is flushed to the disk before Append
/// returns true. The file stays small (ACT-10): every line opens it anew, and an antivirus program reads the whole file
/// each time, so with 20 MB one line cost seconds. Past <see cref="Limit"/> it is put aside as actions.log.1, .2, … (the
/// highest number is the newest; a number is never used twice) and a new one begins.
/// </summary>
public class ActionLogFile(string path) : IActionLog
{
    public const long Limit = 1L << 20;

    /// <summary>Older files are kept up to this much in all: enough for a cleaning of 300,000 files and its restore (HLD-12),
    /// so one of them never pushes its own beginning out.</summary>
    public const long OlderKept = 400L << 20;

    /// <summary>A line slower than this leaves its parts and the size of both files in the diagnostic log.</summary>
    private const int Slow = 250;

    public string Path { get; } = path;

    public static ActionLogFile ForCurrentUser() =>
        new(System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "actions.log"))
        {
            HistoryPath = System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), HistoryFolderName, "actions.log"),
            CopyInBackground = true,
        };

    /// <summary>Beside the program's folder, not in it: uninstalling (and Setup over an existing Cetox) empties
    /// %LOCALAPPDATA%\Cetox, and the action log went with it (inbox 71).</summary>
    public const string HistoryFolderName = "Cetox history";

    /// <summary>The second copy of the log that survives an uninstall (null: none, as in most tests). The log itself
    /// stays where it is and stays the one that counts: the copy never decides whether an action may run.</summary>
    public string? HistoryPath { get; init; }

    /// <summary>Where the reserve for a full disk lies (tests give their own; null: beside the real log).</summary>
    public string? ReservePath { get; init; }

    /// <summary>The second copy is brought up to date beside the work, so nobody waits for it (ACT-10). Off: before
    /// <see cref="Append"/> returns.</summary>
    public bool CopyInBackground { get; init; }

    private readonly object _writing = new(); // a line and the start-up check never mix
    private readonly object _copying = new(); // one hand at the second copy; always taken after _writing, never before
    private readonly object _asking = new();
    private Task? _copier;
    private bool _copyWanted, _asideWanted;
    private bool _copyMissed;

    /// <summary>The size from which a line asks again whether the log can be put aside. Asking reads the whole log, so it
    /// is done once per quarter of the limit and after a batch ended, never for every line of a long batch. -1: not known.</summary>
    private long _askAgainAt = -1;

    /// <summary>So much of the log is surely on the disk; the second copy takes no more. -1: the whole file.</summary>
    private long _flushed = -1;

    public virtual bool Append(string line)
    {
        Exception? last = null;
        bool written, aside = false;
        lock (_writing)
        {
            written = LogReserve.Write(() => TryAppend(line, out last), () => last, ReservePath); // a full disk: the reserve (review D-05)
            if (written && _flushed > Limit)
            {
                if (_askAgainAt < 0) _askAgainAt = _flushed + Limit / 4; // the start has asked already
                aside = Closes(line) || _flushed >= _askAgainAt;
            }
        }
        if (!written) return false;
        if (aside && !CopyInBackground) PutAside();
        CopySoon(aside);
        return true;
    }

    // ----- The second copy --------------------------------------------------------------------------------------------

    /// <param name="aside">First put the log aside if it can be: that reads all of it, so it is done beside the work too.</param>
    private void CopySoon(bool aside = false)
    {
        if (!CopyInBackground)
        {
            CopyNow();
            return;
        }
        lock (_asking)
        {
            _copyWanted = true;
            _asideWanted |= aside;
            _copier ??= Task.Run(CopyWhileWanted);
        }
    }

    private void CopyWhileWanted()
    {
        while (true)
        {
            bool aside;
            lock (_asking)
            {
                if (!_copyWanted)
                {
                    _copier = null;
                    return;
                }
                aside = _asideWanted;
                _copyWanted = _asideWanted = false;
            }
            if (aside) PutAside();
            CopyNow();
        }
    }

    /// <summary>Before the program ends: the second copy gets a moment to be finished. False: not done in time, or it
    /// could not be written (the next line or start makes up for it).</summary>
    public bool WaitForCopy(TimeSpan limit)
    {
        Task? copier;
        lock (_asking) copier = _copier;
        if (copier is not null && !copier.Wait(limit)) return false;
        lock (_copying) return !_copyMissed;
    }

    /// <summary>Brings the second copy up to the log: normally the last line, after a missed write also the ones before it,
    /// and files that were put aside. A copy that is no earlier state of this log is left for <see cref="KeepHistory"/>.
    /// Never fails the action.</summary>
    private void CopyNow()
    {
        if (HistoryPath is null) return;
        var started = Stopwatch.GetTimestamp();
        lock (_copying)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(HistoryPath)!);
                var newest = Older(HistoryPath).LastOrDefault();
                foreach (var n in Older(Path).Where(n => n > newest))
                {
                    // The copy so far is the beginning of the file that was put aside: finished, it is put aside too.
                    if (File.Exists(HistoryPath) && BringUp(Name(Path, n), HistoryPath, () => -1)) File.Move(HistoryPath, Name(HistoryPath, n));
                    else Replace(Name(HistoryPath, n), File.ReadAllBytes(Name(Path, n)));
                }
                if (File.Exists(Path)) BringUp(Path, HistoryPath, () => Interlocked.Read(ref _flushed));
                Trim(HistoryPath);
                _copyMissed = false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _copyMissed = true;
                Diag.Problem("log", "the second copy of the action log was not written; made up for with the next line or at the next start", ex);
            }
        }
        var took = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        if (took > Slow) Diag.Info("log", string.Create(Texts.EnglishFormat, $"the second copy took {took:N0} ms; it has {Kb(HistoryPath)}"));
    }

    /// <summary>Adds to <paramref name="copyPath"/> what <paramref name="logPath"/> has more. False when the copy is not an
    /// earlier state of that file (nothing is written then).</summary>
    /// <param name="upTo">Asked once the file is open: no more than this is taken (-1: all).</param>
    private static bool BringUp(string logPath, string copyPath, Func<long> upTo)
    {
        // Delete is shared: the log may be put aside while it is read here.
        using var log = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var copy = new FileStream(copyPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        var length = upTo() is >= 0 and var sure ? Math.Min(sure, log.Length) : log.Length;
        if (copy.Length > length) return false;
        var end = new byte[(int)Math.Min(copy.Length, 4096)]; // the same end at the same place: an earlier state of this log
        var there = new byte[end.Length];
        copy.Seek(-end.Length, SeekOrigin.End);
        copy.ReadExactly(end);
        log.Seek(copy.Length - there.Length, SeekOrigin.Begin);
        log.ReadExactly(there);
        if (!end.AsSpan().SequenceEqual(there)) return false;
        var buffer = new byte[81920];
        for (var left = length - log.Position; left > 0;)
        {
            var read = log.Read(buffer, 0, (int)Math.Min(left, buffer.Length));
            if (read == 0) break;
            copy.Write(buffer, 0, read);
            left -= read;
        }
        return true;
    }

    /// <summary>
    /// At start, before anything is written: a log that is gone (Cetox was uninstalled and installed again) comes back
    /// from the copy; a log that began anew without the copy (an older Cetox in between) gets its earlier lines back in
    /// front; otherwise the copy is brought up to date. Returns true when earlier history came back.
    /// </summary>
    public bool KeepHistory()
    {
        if (HistoryPath is null) return false;
        lock (_writing)
        lock (_copying)
        {
            try
            {
                var back = Older(Path).Count > 0 ? 0 : OlderBack(); // also when a line was written before this check
                CopyNow(); // files put aside meanwhile; a copy that does not fit is left as it is
                var log = File.Exists(Path) ? File.ReadAllBytes(Path) : [];
                var copy = File.Exists(HistoryPath) ? File.ReadAllBytes(HistoryPath) : [];
                if (log.AsSpan().StartsWith(copy)) // the usual case: the same, or the log is ahead
                {
                    if (log.Length > copy.Length) Replace(HistoryPath, log);
                    return back > 0;
                }
                // Only lines Cetox can read come back, each once, the earlier ones first.
                var here = Lines(log);
                var known = here.ToHashSet(StringComparer.Ordinal);
                var earlier = Lines(copy).Where(l => !known.Contains(l) && ActionLogFormat.Parse([l]).Count == 1).ToList();
                if (earlier.Count == 0) // nothing in it that is not here
                {
                    if (copy.Length > 0) File.Move(HistoryPath, HistoryPath + ".set-aside", overwrite: true);
                    if (log.Length > 0) Replace(HistoryPath, log);
                    return back > 0;
                }
                var joined = Encoding.UTF8.GetBytes(string.Concat(earlier.Concat(here).Select(l => l + "\n")));
                Replace(Path, joined);
                Replace(HistoryPath, joined);
                Diag.Info("log", $"{earlier.Count} earlier lines and {back} older files of the action log came back from its second copy");
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Diag.Problem("log", "the second copy of the action log was not checked", ex);
                return false;
            }
        }

        static string[] Lines(byte[] bytes) => Encoding.UTF8.GetString(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>The files that were put aside come back from the second copy.</summary>
    private int OlderBack()
    {
        var numbers = Older(HistoryPath!);
        foreach (var n in numbers) Replace(Name(Path, n), File.ReadAllBytes(Name(HistoryPath!, n)));
        return numbers.Count;
    }

    // ----- Files put aside --------------------------------------------------------------------------------------------

    /// <summary>At start: a log past its limit (from 0.15.0 and before it can hold 20 MB) is put aside, so that no cleaning
    /// has to wait for it. Never with an unfinished batch in it.</summary>
    public void PutAsideIfLarge()
    {
        PutAside();
        CopySoon();
    }

    /// <summary>Reads without holding up a line; if one came meanwhile, nothing is moved and a later line asks again.</summary>
    private void PutAside()
    {
        try
        {
            if (!File.Exists(Path) || new FileInfo(Path).Length is var size && size <= Limit) return;
            if (ActionLogFormat.AnyUnfinished(Each(Path))) // the next start needs it (Reconcile); a log that cannot be read stays too
            {
                lock (_writing) _askAgainAt = size + Limit / 4;
                return;
            }
            lock (_writing)
            {
                if (!File.Exists(Path) || new FileInfo(Path).Length != size) return;
                var taken = Older(Path).Concat(HistoryPath is null ? [] : Older(HistoryPath)).DefaultIfEmpty(0).Max();
                File.Move(Path, Name(Path, taken + 1));
                Interlocked.Exchange(ref _flushed, 0);
                _askAgainAt = -1;
                Trim(Path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Diag.Problem("log", "the log was not put aside; it goes on in the large file", ex); // held by another program: never a reason to stop
        }
    }

    private static string Name(string path, int number) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{path}.{number}");

    /// <summary>The numbers of the older files, the oldest first.</summary>
    private static List<int> Older(string path)
    {
        var folder = System.IO.Path.GetDirectoryName(path)!;
        if (!Directory.Exists(folder)) return [];
        var name = System.IO.Path.GetFileName(path) + ".";
        return Directory.EnumerateFiles(folder, name + "*").Select(f => System.IO.Path.GetFileName(f))
            .Where(f => f.StartsWith(name, StringComparison.OrdinalIgnoreCase)).Select(f => f[name.Length..]) // on Windows "actions.log.*" finds "actions.log" too
            .Select(n => int.TryParse(n, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : 0)
            .Where(n => n > 0).Order().ToList();
    }

    /// <summary>The oldest files go once all older files together pass <see cref="OlderKept"/>.</summary>
    private static void Trim(string path)
    {
        var files = Older(path).Select(n => new FileInfo(Name(path, n))).ToList();
        var total = files.Sum(f => f.Length);
        foreach (var oldest in files.SkipLast(1).TakeWhile(_ => total > OlderKept))
        {
            total -= oldest.Length;
            oldest.Delete();
        }
    }

    /// <summary>Written beside it and put in place in one step: a crash or a full disk leaves the old file whole.</summary>
    private static void Replace(string path, byte[] bytes)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        var temp = path + ".new";
        try
        {
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }

    /// <summary>A line that ends a batch; its type stands near the beginning.</summary>
    private static bool Closes(string line)
    {
        var begin = line.AsSpan(0, Math.Min(line.Length, 100));
        return begin.Contains("\"finished\"", StringComparison.Ordinal) || begin.Contains("\"reconciled\"", StringComparison.Ordinal);
    }

    private bool TryAppend(string line, out Exception? error)
    {
        error = null;
        try
        {
            var started = Stopwatch.GetTimestamp();
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            var (opened, wrote, flushed) = (TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);
            // Unbuffered: a write that fails leaves nothing pending, so trimming back really trims (review 0.12, 8).
            var bytes = Encoding.UTF8.GetBytes(line.ReplaceLineEndings(" ") + "\n");
            using (var stream = new FileStream(Path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, bufferSize: 1))
            {
                opened = Stopwatch.GetElapsedTime(started);
                var start = stream.Length;
                // A line cut off by a power loss has no end: without this the next line would be glued to it and lost too.
                if (start > 0)
                {
                    stream.Seek(-1, SeekOrigin.End);
                    if (stream.ReadByte() != '\n') bytes = [(byte)'\n', .. bytes];
                }
                stream.Seek(0, SeekOrigin.End);
                try
                {
                    stream.Write(bytes);
                    wrote = Stopwatch.GetElapsedTime(started);
                    stream.Flush(flushToDisk: true);
                    flushed = Stopwatch.GetElapsedTime(started);
                    Interlocked.Exchange(ref _flushed, stream.Length);
                }
                catch (IOException)
                {
                    try { stream.SetLength(start); } catch (IOException) { } // never leave half a line before the next one
                    throw;
                }
            }
            var closed = Stopwatch.GetElapsedTime(started);
            if (closed.TotalMilliseconds > Slow)
                Diag.Info("log", string.Create(Texts.EnglishFormat,
                    $"one line took {closed.TotalMilliseconds:N0} ms: open {opened.TotalMilliseconds:N0}, write {(wrote - opened).TotalMilliseconds:N0}, flush {(flushed - wrote).TotalMilliseconds:N0}, close {(closed - flushed).TotalMilliseconds:N0}; the log has {Kb(Path)}"));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = ex;
            return false;
        }
    }

    private static string Kb(string path)
    {
        try { return string.Create(Texts.EnglishFormat, $"{new FileInfo(path).Length / 1024:N0} KB"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return "an unknown size"; }
    }

    /// <summary>The lines of the current file: every unfinished batch is in it, because a file is put aside only without one.</summary>
    public virtual IReadOnlyList<string> ReadAll() => ReadLines(Path);

    /// <summary>Everything that is kept, the oldest lines first: what the user reads as "the log".</summary>
    public virtual IReadOnlyList<string> ReadWithOlder() =>
        [.. Older(Path).SelectMany(n => ReadLines(Name(Path, n))).Concat(ReadLines(Path)).Distinct(StringComparer.Ordinal)];

    /// <summary>The same one line after the other, never all in memory (HLD-12): for showing the log.</summary>
    public virtual IEnumerable<string> EachWithOlder()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in Older(Path).Select(n => Name(Path, n)).Append(Path))
        {
            StreamReader? reader = null;
            try
            {
                if (File.Exists(path)) reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            using (reader)
                while (reader is not null && Next(reader) is { } line)
                    if (line.Length > 0 && seen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(line.AsSpan()))))) yield return line;
        }

        static string? Next(StreamReader reader)
        {
            try { return reader.ReadLine(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        }
    }

    private static string[] ReadLines(string path)
    {
        try
        {
            return Read(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static string[] Read(string path) => [.. Each(path)];

    /// <summary>One line after the other: after a very large cleaning the whole file is hundreds of megabytes (HLD-12).</summary>
    private static IEnumerable<string> Each(string path)
    {
        if (!File.Exists(path)) yield break;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        while (reader.ReadLine() is { } line)
            if (line.Length > 0) yield return line;
    }
}
