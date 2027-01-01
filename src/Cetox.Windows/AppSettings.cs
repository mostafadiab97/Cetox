using System.Text.Json;

namespace Cetox.Windows;

/// <summary>The user's choices. Stored in %APPDATA%\Cetox\settings.json; unknown keys are kept when saving.</summary>
public sealed class AppSettings
{
    /// <summary>null = not asked yet (the first start asks, P-001).</summary>
    public bool? CheckForUpdatesAtStart { get; set; }

    /// <summary>Warn when a drive has less free space than this percentage (FR-02); null = the default (10 %).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(NumberOrNothing))]
    public int? WarnBelowPercent { get; set; }

    /// <summary>Colour mode chosen in the menu: "system" (follow Windows), "light" or "dark"; null = "system".</summary>
    public string? Theme { get; set; }

    /// <summary>The way remembered on the review sheet: "holding" or "recycle" (P-001). "Delete permanently" is never
    /// remembered, so it is never pre-selected (D-044).</summary>
    public string? RemoveWay { get; set; }

    /// <summary>Days a batch stays in the holding area before Cetox lists it for removal (Q36 A); null = 7.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(NumberOrNothing))]
    public int? HoldingDays { get; set; }

    /// <summary>From how many MB single duplicates are listed (DUP-10): 1, 5, 10 or 50; null = 10.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(NumberOrNothing))]
    public int? DuplicatesFromMb { get; set; }

    /// <summary>Where the window was last closed (Q65 A), one line of <see cref="Cetox.Core.Watch.WindowPlace"/>. Kept as it is
    /// found: a damaged value must never cost the user the other choices in this file.</summary>
    public JsonElement? WindowPlace { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? LastWindowPlace
    {
        get => WindowPlace is { ValueKind: JsonValueKind.String } e ? e.GetString() : null;
        set => WindowPlace = value is null ? null : JsonSerializer.SerializeToElement(value);
    }

    /// <summary>"Remind me in 7 days" (Q61 A): until then the sign-in check does not open Cetox; null = not asked.</summary>
    public DateTimeOffset? SignInQuietUntil { get; set; }

    /// <summary>Keys written by a newer Cetox, kept as they are.</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

/// <summary>A whole number, or nothing when the file holds anything else there: a damaged value costs the user that one choice,
/// never all the others.</summary>
internal sealed class NumberOrNothing : System.Text.Json.Serialization.JsonConverter<int?>
{
    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var number)) return number;
        reader.Skip(); // a list or an object as a whole
        return null;
    }

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is { } number) writer.WriteNumberValue(number);
        else writer.WriteNullValue();
    }
}

/// <summary>
/// Loads and saves <see cref="AppSettings"/>. Writing is atomic (temporary file, then rename, retried briefly when the
/// file is locked) so a crash or a full disk never leaves a half-written file (L-04). A broken file is set aside, not lost.
/// </summary>
public sealed class SettingsStore(string folder)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string Folder { get; } = folder;
    public string FilePath => Path.Join(Folder, "settings.json");

    public static SettingsStore ForCurrentUser() =>
        new(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cetox"));

    /// <summary>True when the file exists but could not be read (locked, no access). Saving is then refused, so the
    /// choices in the unread file are not overwritten with empty ones (review 0.1, finding 8).</summary>
    public bool ReadFailed { get; private set; }

    /// <summary>A damaged file was put aside: the first window says so once (inbox 160).</summary>
    public bool PutAside
    {
        // Beside the settings, because another start without a window (the check at sign-in) may find the damage first.
        get => File.Exists(UnsaidPath);
        set
        {
            try
            {
                if (value) File.WriteAllText(UnsaidPath, "");
                else File.Delete(UnsaidPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private string UnsaidPath => FilePath + ".replaced";

    private ((DateTime, long) Stamp, string Text)? _read;

    public AppSettings Load()
    {
        ReadFailed = false;
        try
        {
            var file = new FileInfo(FilePath);
            if (!file.Exists) return new AppSettings();
            // The text is read again only when the file changed (second review, UI-thread reads): the pages ask for one
            // setting at a time. Each caller still gets its own copy, so nobody changes another's.
            var stamp = (file.LastWriteTimeUtc, file.Length);
            if (_read is not { } read || read.Stamp != stamp) _read = read = (stamp, File.ReadAllText(FilePath));
            return JsonSerializer.Deserialize<AppSettings>(read.Text, Json) ?? new AppSettings();
        }
        catch (JsonException)
        {
            try
            {
                File.Move(FilePath, FilePath + ".broken-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"), overwrite: true);
                PutAside = true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ReadFailed = true; }
            return new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ReadFailed = true;
            return new AppSettings();
        }
    }

    /// <summary>Returns false when the settings could not be written (the caller says so; never silent).</summary>
    public bool Save(AppSettings settings)
    {
        if (ReadFailed) return false;
        var temp = FilePath + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp"; // two windows never share a temp file
        try
        {
            Directory.CreateDirectory(Folder);
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, settings, Json);
                stream.Flush(flushToDisk: true); // on disk before the rename, so a power cut leaves the old or the new file
            }
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(temp, FilePath, overwrite: true);
                    _read = null;
                    return true;
                }
                catch (IOException) when (attempt < 5)
                {
                    Thread.Sleep(50);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return false;
        }
    }
}
