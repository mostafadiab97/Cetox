using Cetox.Core.Cleanup;
using Cetox.Core.Overview;
using Cetox.Core.Reports;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class CleanupTests : IDisposable
{
    private static readonly TextSet T = Texts.English;
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-clean-").FullName;
    private readonly DateTimeOffset _now = DateTimeOffset.Now;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Make(string relative, int bytes, int daysOld = 0, byte fill = 1)
    {
        var path = Path.Join(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = new byte[bytes];
        Array.Fill(data, fill);
        File.WriteAllBytes(path, data);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
        File.SetCreationTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
        return path;
    }

    private IReadOnlyDictionary<string, string> Tokens => new Dictionary<string, string> { ["LocalAppData"] = _root };

    // Requirement: LOK-02
    [Fact]
    public void Every_place_has_its_words_and_a_unique_id()
    {
        Assert.Equal(CleanupCatalog.All.Count, CleanupCatalog.All.Select(l => l.Id).Distinct().Count());
        foreach (var l in CleanupCatalog.All)
        {
            Assert.True(T.CleanupPlaces.TryGetValue(l.Id, out var w), $"no words for {l.Id}");
            Assert.False(string.IsNullOrWhiteSpace(w!.Explain));
            Assert.False(string.IsNullOrWhiteSpace(w.Loss));
        }
    }

    [Fact]
    public void Nothing_in_the_catalog_points_into_documents_or_the_whole_user_folder()
    {
        foreach (var p in CleanupCatalog.All.SelectMany(l => l.Paths))
        {
            Assert.NotEqual("{UserProfile}", p);
            Assert.DoesNotContain("Documents", p, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Desktop", p, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Wildcards_find_every_browser_profile_and_only_existing_folders()
    {
        Make(@"Browser\User Data\Default\Cache\a", 100);
        Make(@"Browser\User Data\Profile 1\Cache\b", 200);
        var found = CleanupCatalog.Expand(@"{LocalAppData}\Browser\User Data\*\Cache", Tokens).ToList();
        Assert.Equal(2, found.Count);
        Assert.Empty(CleanupCatalog.Expand(@"{LocalAppData}\Nothing\*\Cache", Tokens));
        Assert.Empty(CleanupCatalog.Expand(@"{Unknown}\x", Tokens));
    }

    // Requirement: LOK-03
    [Fact]
    public void The_new_Teams_place_holds_only_its_web_cache_not_sign_in_or_chats()
    {
        const string teams = @"Packages\MSTeams_8wekyb3d8bbwe\LocalCache\Microsoft\MSTeams";
        Make(teams + @"\EBWebView\WV2Profile_tfw\Cache\Cache_Data\data_1", 4000);
        Make(teams + @"\EBWebView\WV2Profile_tfw\Local Storage\leveldb\000003.log", 900); // sign-in and settings
        Make(teams + @"\Logs\teams.log", 500);
        var place = CleanupCatalog.All.Single(l => l.Id == "teams-web-cache");
        Assert.Equal(CleanupRisk.Safe, place.Risk);
        Assert.Equal(4000, CleanupMeasurer.Measure(place, Tokens, _now).Bytes);
        Assert.Equal(CleanupRisk.CheckFirst, CleanupCatalog.All.Single(l => l.Id == "teams-cache").Risk); // classic Teams
    }

    [Fact]
    public void Age_and_name_pattern_decide_what_counts()
    {
        Make(@"T\old.tmp", 1000, daysOld: 3);
        Make(@"T\new.tmp", 5000);
        Make(@"E\thumbcache_96.db", 300);
        Make(@"E\other.db", 700);
        var temp = CleanupMeasurer.Measure(new("t", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{LocalAppData}\T"], OlderThan: TimeSpan.FromDays(1)), Tokens, _now);
        Assert.Equal(1000, temp.Bytes);
        var thumbs = CleanupMeasurer.Measure(new("e", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{LocalAppData}\E"], FilePattern: "thumbcache_*.db"), Tokens, _now);
        Assert.Equal(300, thumbs.Bytes);
    }

    // Requirement: DUP-01
    [Fact]
    public void Duplicates_need_the_same_content_not_just_the_same_size()
    {
        Make(@"U\a\film.mp4", 200_000, fill: 7);
        Make(@"U\b\film copy.mp4", 200_000, fill: 7);
        Make(@"U\c\other.mp4", 200_000, fill: 9);
        var sets = CleanupMeasurer.Duplicates([Path.Join(_root, "U")], 100_000);
        var set = Assert.Single(sets);
        Assert.Equal(2, set.Paths.Count);
        Assert.Equal(200_000, set.Extra);
    }

    [Fact]
    public void A_file_reached_through_two_nested_roots_is_not_its_own_duplicate()
    {
        Make(@"Docs\Pictures\photo.raw", 200_000, fill: 3);
        var sets = CleanupMeasurer.Duplicates([Path.Join(_root, "Docs"), Path.Join(_root, @"Docs\Pictures")], 100_000);
        Assert.Empty(sets);
        Assert.Single(CleanupMeasurer.OuterRoots([Path.Join(_root, "Docs"), Path.Join(_root, @"Docs\Pictures"), @"\\server\share"]));
    }

    [Fact]
    public void A_folder_unpacked_recently_with_old_file_times_is_not_a_leftover()
    {
        var path = Make(@"AppData2\SomeTool\pkg.js", 5000, daysOld: 400);
        File.SetCreationTimeUtc(path, DateTime.UtcNow); // unpacked today, file time from the archive (npm: 1985)
        Assert.Empty(CleanupMeasurer.Leftovers([Path.Join(_root, "AppData2")], [], 1000, TimeSpan.FromDays(180), _now));
    }

    [Fact]
    public void Big_old_files_and_leftover_folders()
    {
        Make(@"U\big-old.iso", 3000, daysOld: 400);
        Make(@"U\big-new.iso", 3000);
        Make(@"U\small-old.txt", 10, daysOld: 400);
        var big = CleanupMeasurer.BigOldFiles([Path.Join(_root, "U")], 1000, TimeSpan.FromDays(180), _now);
        Assert.EndsWith("big-old.iso", Assert.Single(big).Path, StringComparison.Ordinal);

        Make(@"AppData\GoneTool\data.bin", 5000, daysOld: 400);
        Make(@"AppData\Notion\data.bin", 5000, daysOld: 400);
        Make(@"AppData\Microsoft\data.bin", 5000, daysOld: 400);
        foreach (var d in Directory.GetDirectories(Path.Join(_root, "AppData"))) Directory.SetCreationTimeUtc(d, DateTime.UtcNow.AddDays(-400));
        var left = CleanupMeasurer.Leftovers([Path.Join(_root, "AppData")], ["Notion Labs, Inc", "Notion"], 1000, TimeSpan.FromDays(180), _now);
        Assert.EndsWith("GoneTool", Assert.Single(left).Path, StringComparison.Ordinal);
    }

    /// <summary>Second review: a folder a service or startup entry still runs from is not a leftover.</summary>
    [Fact]
    public void A_folder_something_still_runs_from_is_not_a_leftover()
    {
        Make(@"AppData4\QuietService\svc.bin", 5000, daysOld: 400);
        Make(@"AppData4\GoneTool\data.bin", 5000, daysOld: 400);
        var root = Path.Join(_root, "AppData4");
        foreach (var d in Directory.GetDirectories(root)) Directory.SetCreationTimeUtc(d, DateTime.UtcNow.AddDays(-400));
        var left = CleanupMeasurer.Leftovers([root], ["Something else"], 1000, TimeSpan.FromDays(180), _now, usedPaths: [Path.Join(root, "QuietService", "svc.exe")]);
        Assert.EndsWith("GoneTool", Assert.Single(left).Path, StringComparison.Ordinal);
    }

    /// <summary>Inbox 62: Windows' web cache is only INetCache\IE (and Low\IE), older than a day; Outlook's opened
    /// attachments and Office's document copies beside it are never offered.</summary>
    // Requirement: LOK-04
    [Fact]
    public void The_internet_cache_leaves_Outlook_and_Office_copies_alone()
    {
        Make(@"Microsoft\Windows\INetCache\IE\AB12CD34\logo.png", 1000, daysOld: 10);
        Make(@"Microsoft\Windows\INetCache\Low\IE\XY98\page.htm", 2000, daysOld: 10);
        Make(@"Microsoft\Windows\INetCache\IE\AB12CD34\fresh.js", 4000, daysOld: 0);
        Make(@"Microsoft\Windows\INetCache\Content.Outlook\Q1W2E3R4\contract (edited).docx", 8000, daysOld: 10);
        Make(@"Microsoft\Windows\INetCache\Content.MSO\5F3A.xlsx", 16000, daysOld: 10);
        Make(@"Microsoft\Windows\INetCache\Content.Word\~WRS0001.tmp", 32000, daysOld: 10);
        var place = CleanupCatalog.All.Single(p => p.Id == "internet-cache");
        Assert.Equal(3000, CleanupMeasurer.Measure(place, Tokens, _now).Bytes);
    }

    /// <summary>Review D-08: a Store app's folder is known by its package name, and a folder holding the user's own
    /// data (a saved game, a password safe) is never called a leftover.</summary>
    // Requirement: DUP-08
    [Fact]
    public void Store_apps_and_folders_with_user_data_are_not_leftovers()
    {
        Make(@"AppData3\SpotifyMusic\cache.bin", 5000, daysOld: 400);
        Make(@"AppData3\OldGame\slot1.sav", 5000, daysOld: 400);
        Make(@"AppData3\GoneTool\data.bin", 5000, daysOld: 400);
        foreach (var d in Directory.GetDirectories(Path.Join(_root, "AppData3"))) Directory.SetCreationTimeUtc(d, DateTime.UtcNow.AddDays(-400));
        var store = CleanupMeasurer.StorePackageNames(["SpotifyAB.SpotifyMusic_1.2.3.0_x64__zpdnekdrzrea0"]).ToList();
        Assert.Contains("SpotifyAB.SpotifyMusic", store);
        Assert.Contains("SpotifyMusic", store);
        var left = CleanupMeasurer.Leftovers([Path.Join(_root, "AppData3")], store, 1000, TimeSpan.FromDays(180), _now);
        Assert.EndsWith("GoneTool", Assert.Single(left).Path, StringComparison.Ordinal);
    }

    [Fact]
    public void Overview_mentions_safe_cleaning_from_one_gigabyte_and_the_report_hides_names_on_request()
    {
        var safe = CleanupCatalog.All.First(l => l.Risk == CleanupRisk.Safe);
        var big = CleanupCatalog.All.First(l => l.Id == CleanupCatalog.BigOldFiles);
        var profile = @"C:\Users\someone";
        var items = new List<CleanupItem>
        {
            new(safe, 2L << 30, 10, []),
            new(big, 900L << 20, 1, [new CleanupEntry(profile + @"\Videos\wedding.mp4", 900L << 20, DateTime.UtcNow)]),
        };
        var card = Assert.Single(Findings.Build(T, [], null, null, items));
        Assert.Equal(FindingTarget.Cleanup, card.Target);
        var text = HealthReport.Build(T, new ReportInput("0.3.0", _now, new WindowsFacts("Windows 10 Pro", "25H2", "26200", 1), [], null, null, null,
            profile, HideFileNames: true, Cleanup: items));
        Assert.Contains(T.CleanupReportHeading, text, StringComparison.Ordinal);
        Assert.Contains(@"%USERPROFILE%\Videos\(.mp4 file)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("wedding", text, StringComparison.Ordinal);
        Assert.DoesNotContain(T.CleanupReportNotLooked, text, StringComparison.Ordinal);
    }

    [Fact]
    public void Report_says_when_clean_up_was_not_looked_at() // owner's 0.3.0 report had no cleanup section and no word why
    {
        var text = HealthReport.Build(T, new ReportInput("0.3.1", _now, new WindowsFacts("Windows 11 Pro", "26H2", "26300", 1), [], null, null, null,
            @"C:\Users\someone"));
        Assert.Contains(T.CleanupReportNotLooked, text, StringComparison.Ordinal);
    }

    [Fact]
    public void Report_says_when_the_look_was_stopped_before_any_place() // review 0.4, finding 5
    {
        var text = HealthReport.Build(T, new ReportInput("0.4.0", _now, new WindowsFacts("Windows 11 Pro", "26H2", "26300", 1), [], null, null, null,
            @"C:\Users\someone", Cleanup: [], CleanupStopped: true));
        Assert.Contains(T.CleanupReportHeading, text, StringComparison.Ordinal);
        Assert.Contains(T.CleanupReportStopped, text, StringComparison.Ordinal);
    }
}
