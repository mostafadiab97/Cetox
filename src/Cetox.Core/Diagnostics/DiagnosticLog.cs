using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cetox.Core.Reports;

namespace Cetox.Core.Diagnostics;

/// <summary>
/// The one door for diagnostic lines (owner's 0.10.0 test, inbox 50): what Cetox looked at, decided and why, so a
/// problem on someone's PC can be followed later. Lines go to the <see cref="DiagnosticLog"/> set at start; without one
/// (tests, the administrator helper) they go nowhere. Writing never throws and never stops the work.
/// Paths are written inside double quotes (<see cref="P"/>) so the copy can hide them reliably.
/// </summary>
public static class Diag
{
    private static DiagnosticLog? _log;

    public static void Use(DiagnosticLog? log) => _log = log;

    public static void Info(string area, string message) => _log?.Write("info", area, message);

    /// <summary>Something went wrong or was skipped; <paramref name="error"/> adds Windows' own message.</summary>
    public static void Problem(string area, string message, Exception? error = null) =>
        _log?.Write("problem", area, error is null ? message : $"{message}: {error.GetType().Name}: {error.Message}");

    /// <summary>A path, quoted for the log.</summary>
    public static string P(string? path) => "\"" + path + "\"";
}

/// <summary>
/// The diagnostic log file: one file a day in Cetox's own folder on this PC, the last <see cref="KeepDays"/> days and
/// at most <see cref="MaxBytes"/> in all (older files go first). It holds real paths and stays on this PC; only
/// <see cref="DiagnosticMask"/> output leaves it, and only when the user clicks "Copy diagnostic log".
/// </summary>
public sealed class DiagnosticLog(string folder, Func<DateTimeOffset>? clock = null)
{
    public const int KeepDays = 7;
    public const long MaxBytes = 5L << 20;
    private const string Prefix = "diag-";

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.Now);
    private readonly Lock _lock = new();
    private long _since = long.MaxValue; // bytes written since the last tidy-up: the first line tidies up

    public string Folder => folder;

    /// <summary>Appends one line (new lines inside it are joined). Never throws: a full disk or a locked file only
    /// loses the line (L-04).</summary>
    public void Write(string level, string area, string message)
    {
        try
        {
            var now = _clock();
            var line = $"{now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture)} {level,-7} {area}: "
                + message.ReplaceLineEndings(" | ") + Environment.NewLine;
            lock (_lock)
            {
                Directory.CreateDirectory(folder);
                if (_since > MaxBytes / 20) { Prune(now); _since = 0; } // at the first line, then every quarter megabyte
                _since += line.Length;
                File.AppendAllText(Path.Join(folder, Prefix + Stamp(now, "yyyyMMdd") + ".log"), line, Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
    }

    /// <summary>Files older than <see cref="KeepDays"/> go; then the oldest while all are over <see cref="MaxBytes"/>.
    /// Today's file over a quarter of the limit is set aside as a part, so the oldest lines can go first.</summary>
    public void Prune(DateTimeOffset now)
    {
        try
        {
            if (!Directory.Exists(folder)) return;
            var today = Path.Join(folder, Prefix + Stamp(now, "yyyyMMdd") + ".log");
            if (File.Exists(today) && new FileInfo(today).Length > MaxBytes / 4)
            {
                var part = 0;
                string name;
                do name = Path.Join(folder, $"{Prefix}{Stamp(now, "yyyyMMdd-HHmmssfff")}-{(part++).ToString("000", CultureInfo.InvariantCulture)}.log"); while (File.Exists(name));
                File.Move(today, name);
            }
            var files = Files().Select(p => new FileInfo(p)).ToList();
            var oldest = now.Date.AddDays(-(KeepDays - 1));
            foreach (var f in files.Where(f => Day(f.Name) is { } d && d < oldest).ToList())
            {
                f.Delete();
                files.Remove(f);
            }
            var total = files.Sum(f => f.Length);
            foreach (var f in files)
            {
                if (total <= MaxBytes) break;
                total -= f.Length;
                f.Delete();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
    }

    /// <summary>Every line kept, oldest first.</summary>
    public string ReadAll()
    {
        lock (_lock)
        {
            var sb = new StringBuilder();
            foreach (var f in Files())
                try { sb.Append(File.ReadAllText(f, Encoding.UTF8)); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return sb.ToString();
        }
    }

    /// <summary>The log files, oldest first (their names sort by day and part).</summary>
    private IEnumerable<string> Files() => !Directory.Exists(folder) ? [] :
        Directory.GetFiles(folder, Prefix + "*.log").Where(p => Day(Path.GetFileName(p)) is not null)
            .OrderBy(p => Path.GetFileName(p)[Prefix.Length..(Prefix.Length + 8)], StringComparer.Ordinal)
            .ThenBy(p => Path.GetFileName(p).Length == Prefix.Length + 12 ? 1 : 0) // the day's parts before the day's file
            .ThenBy(p => p, StringComparer.Ordinal);

    /// <summary>Western digits and calendar whatever the PC's language (a Persian or Thai calendar would break the
    /// names Cetox reads back, review 0.11, 4).</summary>
    private static string Stamp(DateTimeOffset t, string format) => t.ToString(format, CultureInfo.InvariantCulture);

    private static DateTime? Day(string name) =>
        name.StartsWith(Prefix, StringComparison.Ordinal) && name.Length >= Prefix.Length + 12
        && DateTime.TryParseExact(name.AsSpan(Prefix.Length, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}

/// <summary>
/// The copy for "Copy diagnostic log" (inbox 50): every path hidden the way the report hides it (P-002) and more — the
/// user folder becomes %USERPROFILE%, other users "(user)", a work OneDrive "OneDrive (work)", a server "(server)";
/// file names become their kind ("(.jpg file)"); the user's own folder names below Downloads, Documents and the like
/// become "…". Program and Windows folder names (AppData, Program Files, Windows) stay: they say which program it was.
/// Last, the user name and the PC name are replaced anywhere they appear.
/// </summary>
public static class DiagnosticMask
{
    // A path in double quotes; in single quotes up to the quote that ends it (followed by a space, punctuation or the
    // end: "Mum's party" stays inside); unquoted up to the end of the line or a quote, since a space may be part of it
    // (hiding too much is safe, too little is not). Backslash or forward slash.
    private static readonly Regex Paths = new(
        "\"(?<q>(?:[A-Za-z]:[\\\\/]|[\\\\/]{2})[^\"\\r\\n]*)\"" +
        "|'(?<s>(?:[A-Za-z]:[\\\\/]|[\\\\/]{2})[^\\r\\n]*?)'(?=[\\s.,;:)\\]]|$)" +
        "|(?<u>(?:\\b[A-Za-z]:[\\\\/]|(?<![\\w\\\\/])[\\\\/]{2}\\w)[^\"'\\r\\n]*)",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);

    private static readonly Regex Mail = new(@"[\p{L}\p{N}._%+-]+@[\p{L}\p{N}-]+(\.[\p{L}\p{N}-]+)+", RegexOptions.CultureInvariant);

    // "(proxy.company.example:8080)": Windows' network errors name the server they could not reach, also a company's proxy (review X-09).
    private static readonly Regex Host = new(@"(?<=\()(?=[^():\s]*\p{L})[\p{L}\p{N}][\p{L}\p{N}._-]*:\d{1,5}(?=\))", RegexOptions.CultureInvariant);

    private static readonly Regex Sid = new(@"S-1-(5-21|12-1)(-\d+)+", RegexOptions.CultureInvariant);

    /// <summary>Folders whose names describe Windows or programs, not the user: kept whole, down to a temporary folder.</summary>
    private static readonly string[] SystemTops = ["Windows", "Program Files", "Program Files (x86)"];

    /// <summary>Anyone may name what lies in these: nothing below them shows (inbox 151).</summary>
    private static readonly string[] TemporaryFolders = ["Temp", "Tmp"];

    /// <summary>Makers (and Windows' own collections) whose folder in AppData or ProgramData holds one folder per program. Below any
    /// other program's folder the next name can already be the user's ("Notes\\Letters to Anna").</summary>
    private static readonly string[] Makers = ["Microsoft", "Packages", "Programs", "Google", "Mozilla", "Adobe", "Apple", "Apple Computer", "NVIDIA",
        "NVIDIA Corporation", "Intel", "AMD", "JetBrains", "BraveSoftware", "Opera Software", "Oracle", "Autodesk", "Dell", "HP", "Lenovo", "Cetox"];

    public static string Mask(TextSet t, string text, string? userProfile, string? userName, string? machineName)
    {
        var masked = Paths.Replace(text, m =>
        {
            var g = m.Groups["q"].Success ? m.Groups["q"] : m.Groups["s"].Success ? m.Groups["s"] : m.Groups["u"];
            return m.Value[..(g.Index - m.Index)] + MaskPath(t, g.Value, userProfile) + m.Value[(g.Index - m.Index + g.Length)..];
        });
        masked = Sid.Replace(masked, "(account)"); // an account's security number names the account
        masked = Mail.Replace(masked, "(e-mail)");
        masked = Host.Replace(masked, "server");
        // The names as whole words only ("scanning" stays, "alex.smith" loses "alex"); the longer one first.
        foreach (var (name, placeholder) in new[] { (userName, "<user>"), (machineName, "<pc>") }.OrderByDescending(x => x.Item1?.Length ?? 0))
            if (name is { Length: >= 3 })
                masked = Regex.Replace(masked, "(?<![\\p{L}\\p{N}])" + Regex.Escape(name) + "(?![\\p{L}\\p{N}])", placeholder,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return masked;
    }

    /// <summary>One path, hidden as described above.</summary>
    /// <param name="folder">The path is known to be a folder: a dot in its name ("John.Doe") does not make it a file.</param>
    public static string MaskPath(TextSet t, string path, string? userProfile, bool folder = false)
    {
        path = Sid.Replace(path, "(account)"); // the Recycle Bin and the holding area name their folders after the account
        userProfile = userProfile?.Replace('/', '\\');
        folder |= path.EndsWith('\\') || path.EndsWith('/');
        path = path.Replace('/', '\\');
        var trailing = path.EndsWith('\\') ? "\\" : "";
        var core = path.TrimEnd('\\');
        if (core.StartsWith(@"\\", StringComparison.Ordinal))
        {
            var rest = core[2..].Split('\\');
            return @"\\(server)" + (rest.Length > 1 ? @"\…" : "") + (!folder && rest.Length > 1 && IsFile(rest[^1]) ? "\\" + PathPrivacy.HiddenName(t, rest[^1]) : "") + trailing;
        }
        var parts = PathPrivacy.Mask(core, userProfile).Split('\\').ToList();
        // Windows' own things directly on a drive: often the biggest lines, and nobody's name.
        if (parts.Count == 2 && parts[0] != "%USERPROFILE%" && DriveOwn.Contains(parts[1], StringComparer.OrdinalIgnoreCase)) return string.Join('\\', parts) + trailing;
        if (parts.Count <= 1) return string.Join('\\', parts) + trailing;
        // Another account's folder ("C:\Users\<name>") names a person: hidden too (helper review 0.13, 1).
        if (parts[0] != "%USERPROFILE%" && parts.Count > 2 && parts[1].Equals("Users", StringComparison.OrdinalIgnoreCase)
            && !parts[2].Equals("Public", StringComparison.OrdinalIgnoreCase)) parts[2] = "(user)";
        // How many folder names stay: under the user folder AppData's program names; Downloads and the like by name
        // only; Windows and program folders whole; anything else only the drive.
        int keep;
        var inProfile = parts[0] == "%USERPROFILE%" || (parts.Count > 2 && parts[1].Equals("Users", StringComparison.OrdinalIgnoreCase));
        var top = parts[0] == "%USERPROFILE%" ? 1 : inProfile ? 3 : 1;
        var whole = false;
        // A program's folder, and under a known maker the program's own ("Google\\Chrome"); deeper names can be the user's (a
        // mail profile, an e-mail address).
        int Programs(int first) => Math.Min(parts.Count, parts.Count > first && Makers.Contains(parts[first], StringComparer.OrdinalIgnoreCase) ? first + 2 : first + 1);
        if (inProfile && parts.Count > top && parts[top].Equals("AppData", StringComparison.OrdinalIgnoreCase)) keep = Programs(top + 2); // after Local, LocalLow, Roaming
        else if (inProfile) keep = Math.Min(parts.Count, parts.Count > top && KnownInProfile(parts[top]) ? top + 1 : top);
        else if (parts[1].Equals("Cetox Holding", StringComparison.OrdinalIgnoreCase)) keep = Math.Min(parts.Count, 4); // drive, account, batch
        else if (parts[1].Equals("ProgramData", StringComparison.OrdinalIgnoreCase)) keep = Programs(2);
        else if (parts[1].Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase)) (keep, whole) = (Math.Min(parts.Count, 4), true); // drive, bin, account, "$R…"; a deleted folder's files keep their names
        else if (SystemTops.Contains(parts[1], StringComparer.OrdinalIgnoreCase)) (keep, whole) = (parts.Count, true);
        else keep = 1;
        if (parts.FindIndex(1, p => TemporaryFolders.Contains(p, StringComparer.OrdinalIgnoreCase)) is > 0 and var temp) keep = Math.Min(keep, temp + 1);
        var last = parts[^1];
        var file = !folder && IsFile(last);
        var shown = parts.Take(Math.Min(keep, file && keep == parts.Count ? parts.Count - 1 : keep)).ToList();
        var folderCount = parts.Count - (file ? 1 : 0);
        if (shown.Count < folderCount) shown.Add("…");
        if (file) shown.Add(keep == parts.Count && whole ? last : PathPrivacy.HiddenName(t, last));
        return string.Join('\\', shown) + trailing;
    }

    /// <summary>Folders Windows, OneDrive or a program (".nuget") makes in the user folder; any other name there is the
    /// user's own ("Client X") and is hidden (review X-08).</summary>
    private static bool KnownInProfile(string name) => name.StartsWith('.') || name.StartsWith("OneDrive", StringComparison.OrdinalIgnoreCase)
        || ProfileFolders.Contains(name, StringComparer.OrdinalIgnoreCase);

    private static readonly string[] DriveOwn = ["Users", "Windows.old", "pagefile.sys", "hiberfil.sys", "swapfile.sys", "System Volume Information", "Recovery", "PerfLogs"];

    private static readonly string[] ProfileFolders = ["Desktop", "Documents", "Downloads", "Pictures", "Videos", "Music", "AppData", "Favorites",
        "Contacts", "Links", "Saved Games", "Searches", "3D Objects", "Local Settings", "Application Data"];

    /// <summary>A name with a short extension ("a.jpg", "setup.exe") is taken for a file.</summary>
    private static bool IsFile(string name) =>
        Path.GetExtension(name) is { Length: >= 2 and <= 6 } ext && ext[1..].All(char.IsAsciiLetterOrDigit) && name.Length > ext.Length;
}
