using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cetox.Core.Actions;

/// <summary>One file in the holding area: where it came from and where it is kept.</summary>
public sealed record HeldEntry(string Original, string Held, long Size);

/// <summary>
/// The record of one batch in the holding area ("manifest.json" in the batch folder). Written before the first file
/// moves (state "holding", every planned file) and again at the end (state "held", the files really held). A broken
/// manifest is set aside, never overwritten, and the held files stay where they are.
/// </summary>
public sealed record HoldingManifest(int Version, string BatchId, string Drive, DateTimeOffset Made, string State, IReadOnlyList<HeldEntry> Files)
{
    public const int CurrentVersion = 1;
    public const string Holding = "holding", Held = "held";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public long Bytes => Files.Sum(f => f.Size);

    public HeldBatch Batch => new(BatchId, Drive, Made, Bytes, Files.Count);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Null when the text is not a readable manifest of a known version.</summary>
    public static HoldingManifest? FromJson(string text)
    {
        try
        {
            var m = JsonSerializer.Deserialize<HoldingManifest>(text, Json);
            return m is { Version: >= 1 and <= CurrentVersion, Files: not null } && !string.IsNullOrEmpty(m.BatchId) ? m : null;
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
        var dot = original.LastIndexOf('.');
        var slash = original.LastIndexOf('\\');
        var (stem, ext) = dot > slash + 1 ? (original[..dot], original[dot..]) : (original, "");
        for (var i = 1; ; i++)
        {
            var name = $"{stem} (restored{(i == 1 ? "" : " " + i)}){ext}";
            if (!taken(name)) return name;
        }
    }
}
