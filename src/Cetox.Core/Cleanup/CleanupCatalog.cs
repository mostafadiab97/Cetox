namespace Cetox.Core.Cleanup;

/// <summary>How careful the user should be (FR-09). Every level is shown with an icon and words, never colour alone.</summary>
public enum CleanupRisk
{
    /// <summary>Rebuilt or re-downloaded by itself; nothing of yours is lost.</summary>
    Safe,
    /// <summary>Usually fine, but has a cost (re-download, slower first start, needs internet) or needs the app closed.</summary>
    CheckFirst,
    /// <summary>Your own files: only you can decide.</summary>
    YourFiles,
    /// <summary>Windows files that only an administrator can remove: listed for IT.</summary>
    AdminOnly,
}

public enum CleanupGroup { Temporary, Browsers, Apps, Developer, Cloud, Windows, YourFiles }

/// <summary>
/// One place that may hold cleanable data. <see cref="Paths"/> use tokens ({LocalAppData}, {AppData}, {UserProfile},
/// {Temp}, {Windows}, {SystemDrive}, {ProgramData}) and "*" for any one folder name. A path may name a file.
/// <see cref="Scanner"/> marks places measured by a special reader (Recycle Bin, OneDrive, duplicates, ...).
/// <see cref="QuietSubfolders"/>: a sub-folder directly in the place is left alone as a whole while a tool is using it
/// (<see cref="TempRules"/>; Q49 A, D-052).
/// </summary>
public sealed record CleanupLocation(string Id, CleanupGroup Group, CleanupRisk Risk, IReadOnlyList<string> Paths,
    TimeSpan? OlderThan = null, string? FilePattern = null, string? Scanner = null, bool QuietSubfolders = false);

/// <summary>Whether a sub-folder of a temporary folder may be cleaned (LOK-07).</summary>
public enum FolderUse { Quiet, InUse, NotReadable }

/// <summary>
/// Temp files of tools that are still running (inbox 18, Q49 A, D-052). A tool often keeps a whole sub-folder of the
/// temporary folder ("claude-…", "VSCode…") with old, unlocked files it still needs. Such a sub-folder is left alone
/// as a whole when anything in it changed in the last 24 hours, or when its name starts with the name of a running
/// program.
/// </summary>
public static class TempRules
{
    /// <summary>Whether the folder is left alone: in use, or not known because something in it cannot be read.</summary>
    /// <param name="running">Names of running programs (without ".exe").</param>
    public static bool InUse(string folder, DateTimeOffset now, IReadOnlyCollection<string> running) => Look(folder, now, running) != FolderUse.Quiet;

    public static readonly TimeSpan Recent = TimeSpan.FromDays(1);

    /// <param name="running">Names of running programs (without ".exe").</param>
    public static FolderUse Look(string folder, DateTimeOffset now, IReadOnlyCollection<string> running)
    {
        var name = Path.GetFileName(folder.TrimEnd('\\', '/'));
        if (running.Any(r => r.Length >= 3 && name.StartsWith(r, StringComparison.OrdinalIgnoreCase))) return FolderUse.InUse;
        var limit = (now - Recent).UtcDateTime;
        var unread = false;
        var open = new Stack<DirectoryInfo>([new DirectoryInfo(folder)]);
        while (open.TryPop(out var dir))
        {
            try
            {
                if (Changed(dir) > limit) return FolderUse.InUse;
                foreach (var e in dir.EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint }))
                    if (e is DirectoryInfo sub) open.Push(sub);
                    else if (Changed(e) > limit) return FolderUse.InUse;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                if (!unread) Diagnostics.Diag.Problem("walk", "not read " + Diagnostics.Diag.P(dir.FullName), ex);
                unread = true; // what is in it may be in use: the folder is left alone, and said (LOK-05, inbox 153)
            }
        }
        return unread ? FolderUse.NotReadable : FolderUse.Quiet;
    }

    private static DateTime Changed(FileSystemInfo e) => e.LastWriteTimeUtc > e.CreationTimeUtc ? e.LastWriteTimeUtc : e.CreationTimeUtc;
}

/// <summary>The places Cetox looks at (FR-08). Version 0.3 only measures them; nothing is removed before 0.5.</summary>
public static class CleanupCatalog
{
    public const string RecycleBin = "recycle-bin";
    public const string OneDrive = "onedrive-local";
    public const string OldDownloads = "old-downloads";
    public const string BigOldFiles = "big-old-files";
    public const string Duplicates = "duplicates";
    public const string Leftovers = "leftovers";

    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    public static readonly IReadOnlyList<CleanupLocation> All =
    [
        // Temporary files
        new("user-temp", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{Temp}"], OlderThan: Day, QuietSubfolders: true),
        new("error-reports", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{LocalAppData}\Microsoft\Windows\WER", @"{LocalAppData}\CrashDumps"]),
        new("thumbnails", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{LocalAppData}\Microsoft\Windows\Explorer"], FilePattern: "thumbcache_*.db"),
        // Windows' web cache only (inbox 62): INetCache\IE (pages and pictures of Windows' web components) and its
        // protected-mode twin Low\IE, older than a day. The other folders in INetCache are left alone: Content.Outlook
        // (attachments Outlook opened; the user may have edited one), Content.MSO and Content.Word (Office's copies of
        // documents being opened or recovered), Virtualized (apps' own sandboxes).
        new("internet-cache", CleanupGroup.Temporary, CleanupRisk.Safe,
            [@"{LocalAppData}\Microsoft\Windows\INetCache\IE", @"{LocalAppData}\Microsoft\Windows\INetCache\Low\IE"], OlderThan: Day),

        // Browsers: caches only. Passwords, cookies (sign-ins), history and bookmarks are never part of these.
        new("chrome-cache", CleanupGroup.Browsers, CleanupRisk.Safe,
            [@"{LocalAppData}\Google\Chrome\User Data\*\Cache", @"{LocalAppData}\Google\Chrome\User Data\*\Code Cache", @"{LocalAppData}\Google\Chrome\User Data\*\GPUCache"]),
        new("edge-cache", CleanupGroup.Browsers, CleanupRisk.Safe,
            [@"{LocalAppData}\Microsoft\Edge\User Data\*\Cache", @"{LocalAppData}\Microsoft\Edge\User Data\*\Code Cache", @"{LocalAppData}\Microsoft\Edge\User Data\*\GPUCache"]),
        new("firefox-cache", CleanupGroup.Browsers, CleanupRisk.Safe, [@"{LocalAppData}\Mozilla\Firefox\Profiles\*\cache2"]),

        // App caches: rebuilt by the app; best removed while the app is closed.
        // New Teams: only its web page cache (rebuilt from the internet, like a browser's); sign-in and chats stay.
        new("teams-web-cache", CleanupGroup.Apps, CleanupRisk.Safe,
            [@"{LocalAppData}\Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams\EBWebView\*\Cache"]),
        new("teams-cache", CleanupGroup.Apps, CleanupRisk.CheckFirst, [@"{AppData}\Microsoft\Teams\Cache"]), // classic Teams
        new("vscode-cache", CleanupGroup.Apps, CleanupRisk.Safe,
            [@"{AppData}\Code\Cache", @"{AppData}\Code\CachedData", @"{AppData}\Code\Code Cache", @"{AppData}\Code\CachedExtensionVSIXs"]),
        new("chat-media-cache", CleanupGroup.Apps, CleanupRisk.Safe, [@"{AppData}\discord\Cache", @"{AppData}\Slack\Cache"]),
        new("spotify-cache", CleanupGroup.Apps, CleanupRisk.CheckFirst, [@"{LocalAppData}\Spotify\Data"]), // may hold offline songs

        // Developer caches: downloaded again by the next build (slower once, needs internet).
        new("package-caches", CleanupGroup.Developer, CleanupRisk.CheckFirst,
            [@"{LocalAppData}\npm-cache", @"{LocalAppData}\Yarn\Cache", @"{LocalAppData}\pip\Cache", @"{UserProfile}\.nuget\packages",
             @"{UserProfile}\.gradle\caches", @"{UserProfile}\.m2\repository", @"{UserProfile}\.cargo\registry\cache"]),
        new("embedded-tool-caches", CleanupGroup.Developer, CleanupRisk.CheckFirst,
            [@"{UserProfile}\STM32Cube\Repository", @"{LocalAppData}\Arduino15\staging"]),
        // Note: .m2 also holds artifacts built here with "mvn install"; the words say so.

        // Cloud
        new(OneDrive, CleanupGroup.Cloud, CleanupRisk.CheckFirst, [], Scanner: OneDrive),

        // Windows: listed for IT (removing needs administrator rights, FR-16)
        new("windows-temp", CleanupGroup.Windows, CleanupRisk.AdminOnly, [@"{Windows}\Temp"]),
        new("update-downloads", CleanupGroup.Windows, CleanupRisk.AdminOnly, [@"{Windows}\SoftwareDistribution\Download"]),
        new("delivery-optimization", CleanupGroup.Windows, CleanupRisk.AdminOnly,
            [@"{Windows}\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"]),
        new("windows-old", CleanupGroup.Windows, CleanupRisk.AdminOnly, [@"{SystemDrive}\Windows.old"]),
        new("memory-dumps", CleanupGroup.Windows, CleanupRisk.AdminOnly, [@"{Windows}\MEMORY.DMP", @"{Windows}\Minidump", @"{Windows}\LiveKernelReports"]),
        new("hibernation-file", CleanupGroup.Windows, CleanupRisk.AdminOnly, [@"{SystemDrive}\hiberfil.sys"]),
        new(Actions.OldDrivers.PlaceId, CleanupGroup.Windows, CleanupRisk.AdminOnly, [], Scanner: Actions.OldDrivers.PlaceId),
        new(Actions.AdminCatalog.ProgramLeftovers, CleanupGroup.Windows, CleanupRisk.AdminOnly, [], Scanner: Actions.AdminCatalog.ProgramLeftovers),

        // Your files: only you can decide
        new(RecycleBin, CleanupGroup.YourFiles, CleanupRisk.YourFiles, [], Scanner: RecycleBin),
        new(OldDownloads, CleanupGroup.YourFiles, CleanupRisk.YourFiles, ["{Downloads}"], OlderThan: TimeSpan.FromDays(90), Scanner: OldDownloads),
        new(BigOldFiles, CleanupGroup.YourFiles, CleanupRisk.YourFiles, [], Scanner: BigOldFiles),
        new(Duplicates, CleanupGroup.YourFiles, CleanupRisk.YourFiles, [], Scanner: Duplicates),
        new(Leftovers, CleanupGroup.YourFiles, CleanupRisk.CheckFirst, [], Scanner: Leftovers),
    ];

    /// <summary>Turns a catalog path into real folders: tokens replaced, "*" expanded to every folder that exists.</summary>
    public static IEnumerable<string> Expand(string pattern, IReadOnlyDictionary<string, string> tokens)
    {
        var path = pattern;
        foreach (var (key, value) in tokens) path = path.Replace("{" + key + "}", value, StringComparison.OrdinalIgnoreCase);
        if (path.Contains('{', StringComparison.Ordinal)) yield break; // a token this PC does not have
        var parts = path.Split('\\');
        IEnumerable<string> current = [parts[0] + "\\"];
        for (var i = 1; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.Length == 0) continue;
            current = part == "*"
                ? current.SelectMany(SafeSubfolders)
                : current.Select(c => Path.Join(c, part));
        }
        foreach (var p in current)
            if (Directory.Exists(p) || File.Exists(p)) yield return p;
    }

    private static IEnumerable<string> SafeSubfolders(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetDirectories(folder) : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>The programs that keep files of a place open while they run, by Windows' process name and the name the user
    /// knows; the review says which of them are open.</summary>
    public static IReadOnlyList<(string Process, string Shown)> AppsOf(string placeId) => placeId switch
    {
        "chrome-cache" => [("chrome", "Chrome")],
        "edge-cache" or "internet-cache" => [("msedge", "Edge")],
        "firefox-cache" => [("firefox", "Firefox")],
        "vscode-cache" => [("Code", "VS Code")],
        "teams-web-cache" => [("ms-teams", "Teams")],
        "teams-cache" => [("Teams", "Teams")],
        "spotify-cache" => [("Spotify", "Spotify")],
        "chat-media-cache" => [("Discord", "Discord"), ("slack", "Slack")],
        _ => [],
    };
}

/// <summary>Totals per risk level, for the tiles and the Overview card.</summary>
public static class CleanupSummary
{
    public static IReadOnlyDictionary<CleanupRisk, long> ByRisk(IEnumerable<CleanupItem> items) =>
        Enum.GetValues<CleanupRisk>().ToDictionary(r => r, r => items.Where(i => i.Location.Risk == r).Sum(i => i.Bytes));

    /// <summary>The Overview mentions safe cleaning from this much on (smaller amounts are not worth a card).</summary>
    public const long WorthMentioning = 1L << 30;
}
