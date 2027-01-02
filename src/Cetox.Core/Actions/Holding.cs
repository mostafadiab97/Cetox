using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Cetox.Core.Actions;

/// <summary>One file in the holding area: where it came from, where it is kept, and what it was.</summary>
/// <param name="Original">Where the file was, and where Restore puts it back.</param>
/// <param name="Held">Where the copy was put. Shown and logged only: Cetox works out the place again from the batch
/// folder and <paramref name="Original"/> before it touches anything (review 0.5, B1).</param>
/// <param name="Sha256">SHA-256 (hex) of the checked copy; Restore puts back only that exact content.</param>
public sealed record HeldEntry(string Original, string Held, long Size, string? Sha256 = null);

/// <summary>A folder the batch took files out of, with its dates before that (inbox 105). Taking files out, or making the
/// folder again, gives it today's date; Cetox would then take it for a folder in use and leave its files alone.</summary>
/// <param name="AfterUtc">Its changed date right after the batch: when a restore still finds this one, nobody but Cetox
/// changed the folder, and the old date is right again. Null: not there any more, or not known.</param>
public sealed record FolderDate(string Path, DateTime CreatedUtc, DateTime ChangedUtc, DateTime? AfterUtc = null)
{
    /// <summary>The changed date the folder gets once its files are back.</summary>
    /// <param name="before">Its changed date just before the restore; null when the restore made the folder.</param>
    public DateTime Back(DateTime? before) => before is not { } was || was == AfterUtc || was == ChangedUtc ? ChangedUtc : was;
}

/// <summary>What Cetox was doing when it stopped in the middle (inbox 152).</summary>
public enum BrokenOffKind
{
    /// <summary>A cleaning into the holding area.</summary>
    Holding,
    /// <summary>A cleaning into the Recycle Bin or for good.</summary>
    Cleaning,
    Restore,
    Removal,
    /// <summary>The cleaning had ended; only its list could not be saved then.</summary>
    ListSetRight,
}

/// <summary>Work that was broken off (a crash, a power cut), as the next start found it.</summary>
/// <param name="Began">When that work began, as the log says.</param>
/// <param name="Held">Files of this batch that are still in the holding area now.</param>
public sealed record BrokenOff(string Batch, IReadOnlyList<FileResult> Results, BrokenOffKind Kind, DateTimeOffset Began, int Held)
{
    /// <summary>One line for the user: which work it was, when, what it had done, and how many files are still held.</summary>
    public string Line(TextSet t) => t.BrokenOffLine(Kind, Began, Results.Count(r => r.Outcome == Outcome.Done),
        Results.Count(r => r.Outcome is not (Outcome.Done or Outcome.Failed)), Results.Count(r => r.Outcome == Outcome.Failed), Held);
}

/// <summary>
/// The record of one batch in the holding area. Cetox's own copy, in the user's private app folder, is the only one it
/// trusts (review 0.5, B1); a copy for people lies next to the held files. Written before the first file moves (state
/// "holding", every planned file) and again at the end (state "held", the files really held).
/// </summary>
/// <param name="KeepDays">Days this batch is kept at least (null: the user's setting).</param>
/// <param name="Dates">The dates of the folders the files came from, below their place (inbox 105).</param>
/// <param name="Group">For a part of a very large cleaning (HLD-12): the id all its parts share, which is the plan's own.</param>
/// <param name="Folders">Empty folders of copied folders the batch removed (inbox 49): a restore makes them again.</param>
public sealed record HoldingManifest(int Version, string BatchId, string Drive, DateTimeOffset Made, string State, IReadOnlyList<HeldEntry> Files, int? KeepDays = null,
    IReadOnlyList<string>? Folders = null, IReadOnlyList<FolderDate>? Dates = null, string? Group = null)
{
    public const int CurrentVersion = 1;
    public const string Holding = "holding", Held = "held";

    /// <summary>Larger lists are not read at all (a batch of 20,000 files is about 6 MB).</summary>
    public const int MaxBytes = 64 << 20;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <summary>The batch id Cetox makes (<see cref="CleanupPlan.NewId"/>): date, time and four hex digits.</summary>
    public static readonly Regex BatchIdPattern = new(@"^\d{8}-\d{6}-[0-9a-f]{4}$", RegexOptions.CultureInvariant);

    private static readonly Regex DrivePattern = new(@"^[A-Z]:$", RegexOptions.CultureInvariant);
    private static readonly Regex HashPattern = new(@"^[0-9A-F]{64}$", RegexOptions.CultureInvariant);

    public long Bytes => Files.Sum(f => f.Size);

    /// <summary>The stored lists this stands for, when a very large cleaning is shown as one (<see cref="HoldingParts.Together(IEnumerable{HoldingManifest})"/>).</summary>
    [JsonIgnore]
    public IReadOnlyList<HoldingManifest> Parts { get; init; } = [];

    public HeldBatch Batch => new(BatchId, Drive, Made, Bytes, Files.Count, KeepDays);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>The same as bytes for a file (no second copy of a large list in memory).</summary>
    public byte[] ToUtf8() => JsonSerializer.SerializeToUtf8Bytes(this, Json);

    /// <summary>Room each file's fingerprint takes when the list is written again at the end ("Sha256": 64 digits).</summary>
    public const int FingerprintRoom = 96;

    /// <summary>
    /// Whether the list of this batch would be too large to be read back once every file has its fingerprint (inbox 63):
    /// such a batch could not be shown or restored, so it is refused before the first file moves.
    /// </summary>
    /// <param name="folders">The folders of copied folders the batch may remove; the final list names them too.</param>
    public bool TooLarge(IEnumerable<string>? folders = null) =>
        ToUtf8().LongLength + (long)Files.Count * FingerprintRoom
        + (Dates?.Count ?? 0) * 64L // each gets one more date at the end
        + (folders ?? []).Sum(f => 2L * Encoding.UTF8.GetByteCount(f) + 16) > MaxBytes; // escaped backslashes, quotes, indent

    /// <summary>Every folder between each planned file of a copied folder and that copied folder itself.</summary>
    public static IReadOnlyCollection<string> CopiedFolders(IEnumerable<PlannedFile> files)
    {
        var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in files.Where(f => f.CopyFolder is not null))
            for (var d = Path.GetDirectoryName(f.Path); d is not null && d.Length >= f.CopyFolder!.Length && all.Add(d); d = Path.GetDirectoryName(d)) { }
        return all;
    }

    /// <summary>Null when the list is sound; otherwise why it is not used. Every path must be a full, plain Windows path
    /// (the safety guard's rules). A held file without a fingerprint stays listed but is never put back.</summary>
    public string? Problem()
    {
        if (Version is < 1 or > CurrentVersion) return "unknown version";
        if (BatchId is null || !BatchIdPattern.IsMatch(BatchId)) return "not a Cetox batch id";
        if (Drive is null || !DrivePattern.IsMatch(Drive)) return "not a drive";
        if (State is not (Holding or Held)) return "unknown state";
        if (Group is not null && !BatchIdPattern.IsMatch(Group)) return "not a Cetox batch id";
        if (Files is null) return "no file list";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in Files)
        {
            if (f is null) return "an empty entry";
            if (SafetyGuard.Normal(f.Original) is not { } normal || !string.Equals(normal, f.Original, StringComparison.Ordinal)) return "a path that is not plain";
            if (normal.Length <= 3) return "a drive root";
            if (!seen.Add(normal)) return "a file listed twice";
            if (f.Size < 0) return "a negative size";
            if (f.Held is null) return "no held place";
            if (f.Sha256 is { } h && !HashPattern.IsMatch(h)) return "not a fingerprint";
        }
        foreach (var d in Folders ?? [])
            if (SafetyGuard.Normal(d) is not { } n || !string.Equals(n, d, StringComparison.Ordinal) || n.Length <= 3) return "a folder that is not plain";
        foreach (var d in Dates ?? [])
            if (d is null || SafetyGuard.Normal(d.Path) is not { } n || !string.Equals(n, d.Path, StringComparison.Ordinal) || n.Length <= 3
                || d.CreatedUtc.Year < 1602 || d.ChangedUtc.Year < 1602) return "a folder date that is not sound";
        return null;
    }

    /// <summary>The folders between each file and its place, the place itself left out.</summary>
    public static IReadOnlyCollection<string> FoldersOf(IEnumerable<PlannedFile> files)
    {
        var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in files)
            for (var d = AdminCatalog.Parent(f.Path); SafetyGuard.Inside(d, f.Root) && all.Add(d); d = AdminCatalog.Parent(d)) { }
        return all;
    }

    /// <summary><see cref="FromJson"/> for the bytes of a file.</summary>
    public static HoldingManifest? FromUtf8(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaxBytes) return null;
        if (bytes.StartsWith(Encoding.UTF8.Preamble)) bytes = bytes[3..];
        try { return JsonSerializer.Deserialize<HoldingManifest>(bytes, Json) is { } m && m.Problem() is null ? m : null; }
        catch (JsonException) { return null; }
    }

    /// <summary>Null when the text is not a sound list (<see cref="Problem"/>), never an exception.</summary>
    public static HoldingManifest? FromJson(string text)
    {
        if (text.Length > MaxBytes) return null;
        try
        {
            var m = JsonSerializer.Deserialize<HoldingManifest>(text, Json);
            return m is not null && m.Problem() is null ? m : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>When a restored file's original place is taken by a new file, the user chooses per batch (0.5 plan, section 3).</summary>
public enum RestoreConflict
{
    /// <summary>Restore next to it as "name (restored).ext".</summary>
    KeepBoth,
    /// <summary>Leave that one in the holding area.</summary>
    Skip,
}

public static class RestoreNames
{
    /// <summary>"C:\a\cache.db" → "C:\a\cache (restored).db", then "(restored 2)", … until <paramref name="taken"/> says free.</summary>
    public static string Free(string original, Func<string, bool> taken)
    {
        if (!taken(original)) return original;
        var (stem, ext) = Split(original);
        for (var i = 1; ; i++)
        {
            var name = $"{stem} (restored{(i == 1 ? "" : " " + i)}){ext}";
            if (!taken(name)) return name;
        }
    }

    /// <summary>Whether <paramref name="candidate"/> is a name <see cref="Free"/> could give <paramref name="original"/>
    /// (the original itself or one of its "(restored …)" names). Used to find Cetox's own leftovers after a crash.</summary>
    public static bool IsNameFor(string original, string candidate)
    {
        if (string.Equals(original, candidate, StringComparison.OrdinalIgnoreCase)) return true;
        var (stem, ext) = Split(original);
        if (!candidate.StartsWith(stem + " (restored", StringComparison.OrdinalIgnoreCase) || !candidate.EndsWith(")" + ext, StringComparison.OrdinalIgnoreCase)) return false;
        var middle = candidate[(stem.Length + " (restored".Length)..^(ext.Length + 1)];
        return middle.Length == 0 || (middle[0] == ' ' && middle.Length > 1 && middle[1..].All(char.IsAsciiDigit));
    }

    private static (string Stem, string Ext) Split(string path)
    {
        var dot = path.LastIndexOf('.');
        var slash = path.LastIndexOf('\\');
        return dot > slash + 1 ? (path[..dot], path[dot..]) : (path, "");
    }
}
