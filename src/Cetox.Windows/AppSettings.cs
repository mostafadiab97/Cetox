using System.Text.Json;

namespace Cetox.Windows;

/// <summary>The user's choices. Stored in %APPDATA%\Cetox\settings.json; unknown keys are kept when saving.</summary>
public sealed class AppSettings
{
    /// <summary>null = not asked yet (the first start asks, P-001).</summary>
    public bool? CheckForUpdatesAtStart { get; set; }

    /// <summary>Keys written by a newer Cetox, kept as they are.</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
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

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Json) ?? new AppSettings();
        }
        catch (JsonException)
        {
            try { File.Move(FilePath, FilePath + ".broken-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"), overwrite: true); }
            catch (IOException) { }
            return new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Returns false when the settings could not be written (the caller says so; never silent).</summary>
    public bool Save(AppSettings settings)
    {
        var temp = FilePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Json));
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(temp, FilePath, overwrite: true);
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
