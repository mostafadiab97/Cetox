using Cetox.Core;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Processes;
using Cetox.Core.Startup;

namespace Cetox.Windows;

/// <summary>
/// The invented "Example PC" for the website pictures (Q52 A, D-055, inbox 35): a hidden test switch
/// ("--example-pc", like "--theme"; in no menu and no user document) makes the probes answer from this one file instead
/// of reading the PC. Everything here is made up — nothing from the owner's or any real PC (P-002). Nothing is changed
/// or deleted in this mode.
/// </summary>
public static class ExamplePc
{
    /// <summary>Set once at start by the switch; never by anything else.</summary>
    public static bool Active { get; set; }

    public const string Profile = @"C:\Users\Alex";

    private const long GB = 1L << 30, MB = 1L << 20;

    public static WindowsFacts Windows { get; } = new("Windows 11 Home", "24H2", "26100", 2605, "Core");

    public static IReadOnlyList<DriveFacts> Drives { get; } =
    [
        new("C:", 237 * GB, 12 * GB),
        new("D:", 931 * GB, 400 * GB),
    ];

    public static (long Total, long Available) Memory { get; } = (16 * GB, 7 * GB);

    /// <summary>The invented startup list, with the switches flipped on its page (in memory only: the Example PC never
    /// changes Windows; before 0.13 "Turn off" there reached the real registry).</summary>
    public static IReadOnlyList<StartupItem> Startup =>
        StartupList.Select(i => Switched.TryGetValue(i.Key!, out var on) ? i with { Enabled = on } : i).ToList();

    private static readonly Dictionary<string, bool> Switched = new(StringComparer.Ordinal);

    /// <summary>"Turn off" / "Turn on" on the Example PC: remembered for this run, nothing written.</summary>
    public static void Switch(StartupItem item, bool on) => Switched[item.Key!] = on;

    private static readonly IReadOnlyList<StartupItem> StartupList =
    [
        Item("OneDrive", @"C:\Program Files\Microsoft OneDrive\OneDrive.exe", "Microsoft Corporation", "Microsoft OneDrive", true),
        Item("Spotify", Profile + @"\AppData\Roaming\Spotify\Spotify.exe", "Spotify AB", "Spotify", true),
        Item("Microsoft Teams", Profile + @"\AppData\Local\Microsoft\WindowsApps\ms-teams.exe", "Microsoft Corporation", "Microsoft Teams", true),
        Item("Steam", @"C:\Program Files (x86)\Steam\steam.exe", "Valve Corporation", "Steam Client Bootstrapper", true),
        Item("Google Chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", "Google LLC", "Google Chrome", false),
    ];

    private static StartupItem Item(string name, string exe, string publisher, string description, bool on) =>
        new(name, $"\"{exe}\"", exe, StartupScope.ThisUser, StartupSource.RegistryRun, on, publisher, description, FileExists: true, Key: name);

    public static IReadOnlyList<AppUsage> Running { get; } =
    [
        new("chrome", "Google Chrome", 23, 1900 * MB, 6.5, false, HasWindow: true),
        new("ms-teams", "Microsoft Teams", 7, 820 * MB, 2.1, false, HasWindow: true),
        new("Spotify", "Spotify", 6, 410 * MB, 0.8, false, HasWindow: true),
        new("steamwebhelper", "Steam", 9, 380 * MB, 0.4, false),
        new("explorer", "Windows Explorer", 1, 160 * MB, 0.3, false, HasWindow: true),
        new("OneDrive", "Microsoft OneDrive", 1, 95 * MB, 0.1, false),
    ];

    /// <summary>About 4 GB that is safe to clean, and the usual places that need a look.</summary>
    private static readonly Dictionary<string, (long Bytes, int Files)> Sizes = new()
    {
            ["user-temp"] = (1600 * MB, 4210),
            ["chrome-cache"] = (1100 * MB, 9120),
            ["edge-cache"] = (420 * MB, 3100),
            ["recycle-bin"] = (650 * MB, 38),
            ["thumbnails"] = (180 * MB, 12),
            ["error-reports"] = (300 * MB, 64),
            ["internet-cache"] = (160 * MB, 2300),
            ["teams-web-cache"] = (240 * MB, 1800),
            ["old-downloads"] = (2300 * MB, 41),
            ["spotify-cache"] = (900 * MB, 310), // "Check first" has a number too (Brand's re-shoot list)
            ["windows-temp"] = (0, 0),
            ["update-downloads"] = (0, 0),
    };

    public static IReadOnlyList<CleanupItem> Cleanup()
    {
        var sizes = Sizes;
        // Admin places are left out (empty): they would start the real Windows prompt and read this PC (review 0.10, 1).
        return CleanupCatalog.All.Select(loc => sizes.TryGetValue(loc.Id, out var s) && loc.Risk != CleanupRisk.AdminOnly
            ? new CleanupItem(loc, s.Bytes, s.Files, [])
            : new CleanupItem(loc, 0, 0, [])).ToList();
    }

    /// <summary>The files a review lists for the ticked places (invented names).</summary>
    public static IReadOnlyList<PlannedFile> Planned(IEnumerable<CleanupLocation> places)
    {
        var old = new DateTime(2026, 9, 2, 9, 0, 0, DateTimeKind.Utc);
        var files = new List<PlannedFile>();
        foreach (var place in places)
        {
            var (root, names) = place.Id switch
            {
                "user-temp" => (Profile + @"\AppData\Local\Temp", new[] { @"setup-cache\package.msi", "chrome_installer.log", @"7zO41C2\readme.txt", "tmp4F2A.tmp", "wct3D1.tmp" }),
                "chrome-cache" => (Profile + @"\AppData\Local\Google\Chrome\User Data\Default\Cache\Cache_Data", new[] { "data_1", "data_2", "data_3", "f_00a1b2", "f_00a1c9" }),
                "edge-cache" => (Profile + @"\AppData\Local\Microsoft\Edge\User Data\Default\Cache\Cache_Data", new[] { "data_1", "data_2", "f_0001f3" }),
                "error-reports" => (Profile + @"\AppData\Local\Microsoft\Windows\WER\ReportArchive", new[] { @"AppCrash_game.exe_4f1\Report.wer", @"AppHang_photos.exe_9c2\Report.wer" }),
                "internet-cache" => (Profile + @"\AppData\Local\Microsoft\Windows\INetCache", new[] { @"IE\2K4L9QZ1\logo[1].png", @"IE\8HD2XQ4M\style[1].css" }),
                "thumbnails" => (Profile + @"\AppData\Local\Microsoft\Windows\Explorer", new[] { "thumbcache_256.db", "thumbcache_1024.db" }),
                "teams-web-cache" => (Profile + @"\AppData\Local\Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams\EBWebView\WV2Profile_tfw\Cache", new[] { @"Cache_Data\data_1", @"Cache_Data\data_2" }),
                _ => ("", Array.Empty<string>()),
            };
            if (root.Length == 0 || !Sizes.TryGetValue(place.Id, out var total)) continue;
            // As many files as the look counted, adding up to its size, so the review and the list agree.
            var each = total.Bytes / total.Files;
            for (var i = 0; i < total.Files; i++)
            {
                var name = i < names.Length ? names[i] : place.Id.Contains("cache") ? $@"Cache_Data\f_{i:x6}" : $"tmp{i * 7919 % 65536:X4}.tmp";
                var size = i == total.Files - 1 ? total.Bytes - each * (total.Files - 1) : each / 2 + each * (i * 37 % 100) / 100;
                files.Add(new PlannedFile(Path.Join(root, name), size, old, place.Id, root));
            }
        }
        return files;
    }

    /// <summary>The stand-in readers: everything from this file, nothing read from or written to the PC.</summary>
    public static PcReaders Readers { get; } = new()
    {
        Windows = () => Windows,
        Memory = () => Memory,
        Drives = () => Drives,
        Startup = () => new StartupReading(Startup, []),
        Running = _ => Task.FromResult(Running),
        Cleanup = (progress, cancel, _) => Task.Run(() => // like the real look: the page takes reports only while its look runs
        {
            var items = Cleanup();
            foreach (var item in items) progress?.Report(item);
            return items;
        }, cancel),
        AwayUserFolders = () => [],
        Status = null,
        DrivesForAdvice = () => Task.FromResult<IReadOnlyList<Cetox.Core.Hardware.DriveForAdvice>?>(
        [
            new("C:", "SSD", Cetox.Core.Status.DiskHealth.Healthy, Drives[0].PercentFree, HoldsWindows: true),
            new("D:", "HDD", Cetox.Core.Status.DiskHealth.Healthy, Drives[1].PercentFree, HoldsWindows: false),
        ]),
        ActionLog = () => new ClosedLog(),
        Holding = log => new HoldingStore(log, NoFolder, holdDrives: () => []),
    };

    /// <summary>A folder that cannot exist (the name holds a sign Windows does not allow).</summary>
    private const string NoFolder = @"C:\Cetox example <none>";

    /// <summary>A log that takes no line and holds none: without a line, no action on files runs (L-04).</summary>
    private sealed class ClosedLog() : ActionLogFile(NoFolder + @"\actions.log")
    {
        public override bool Append(string line) => false;

        public override IReadOnlyList<string> ReadAll() => [];
        public override IReadOnlyList<string> ReadWithOlder() => [];
        public override IEnumerable<string> EachWithOlder() => [];
    }
}
