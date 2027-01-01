using System.Text.RegularExpressions;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>CHK-01, CHK-03, CHK-04 with real files in a made-up user folder: what each "Check first" place plans, what stays,
/// and that holding, restoring and deleting work as for every other place. Written before the code (D-079).</summary>
public sealed class CheckFirstTests : IDisposable
{
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-check-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly ActionLogFile _log;
    private readonly List<string> _batches = [];
    private static readonly DateTimeOffset Now = DateTimeOffset.Now;
    private static readonly string[] Whole = ["teams-cache", "spotify-cache", "package-caches", "embedded-tool-caches"];

    public static TheoryData<string> WholePlaces => new(Whole);

    public CheckFirstTests()
    {
        foreach (var d in new[] { Tokens["AppData"], Tokens["LocalAppData"], Downloads }) Directory.CreateDirectory(d);
        _log = new ActionLogFile(Path.Join(_root, "log", "actions.jsonl"));
    }

    public void Dispose()
    {
        foreach (var b in _batches)
            try { Directory.Delete(HoldingStore.BatchFolder(HoldDrive!, HoldingStore.CurrentSid(), b), true); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        try { Directory.Delete(_root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>The runner has a second fixed drive (D:); a PC without one skips the holding part.</summary>
    private static string? HoldDrive => DriveInfo.GetDrives().FirstOrDefault(d => d.DriveType == DriveType.Fixed && d.IsReady
        && !Path.GetTempPath().StartsWith(d.Name, StringComparison.OrdinalIgnoreCase))?.Name.TrimEnd('\\');

    private string User => Path.Join(_root, "user");
    private string Downloads => Path.Join(User, "Downloads");

    private Dictionary<string, string> Tokens => new()
    {
        ["UserProfile"] = User, ["AppData"] = Path.Join(User, @"AppData\Roaming"), ["LocalAppData"] = Path.Join(User, @"AppData\Local"), ["Downloads"] = Downloads,
    };

    /// <summary>As on a real PC: the user's folder itself and the personal folders are guarded.</summary>
    private SafetyGuard Guard(params string[] never) => new(never, [User], personal: [Path.Join(User, "Documents"), Downloads]);

    private static CleanupLocation Place(string id) => CleanupCatalog.All.Single(l => l.Id == id);

    private string Make(string path, int daysOld = 200, int? createdDaysAgo = null)
    {
        if (!Path.IsPathRooted(path)) path = Path.Join(User, path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = new byte[3000 + path.Length];
        new Random(path.Length).NextBytes(data);
        File.WriteAllBytes(path, data);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
        File.SetCreationTimeUtc(path, DateTime.UtcNow.AddDays(-(createdDaysAgo ?? daysOld)));
        return path;
    }

    /// <summary>Two old files in every folder the place names, one of them in a sub-folder; stars become a name.</summary>
    private List<string> Fill(string id)
    {
        var place = Place(id);
        var made = new List<string>();
        foreach (var pattern in place.Paths)
        {
            var folder = Regex.Replace(pattern, @"\{(\w+)\}", m => Tokens.TryGetValue(m.Groups[1].Value, out var t) ? t : Path.Join(User, m.Groups[1].Value)).Replace("*", "Qz", StringComparison.Ordinal);
            Assert.StartsWith(User, folder, StringComparison.OrdinalIgnoreCase); // the test stays in its own folder
            var name = place.FilePattern?.Replace("*", "qz", StringComparison.Ordinal) ?? "qz.bin";
            made.Add(Make(Path.Join(folder, name)));
            made.Add(Make(Path.Join(folder, "deep", name)));
        }
        Assert.NotEmpty(made);
        Quiet();
        return made.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private void Quiet()
    {
        var old = DateTime.UtcNow.AddDays(-200);
        foreach (var d in Directory.GetDirectories(User, "*", SearchOption.AllDirectories)) { Directory.SetCreationTimeUtc(d, old); Directory.SetLastWriteTimeUtc(d, old); }
    }

    /// <summary>What a new download never brings back, beside the caches.</summary>
    private Dictionary<string, byte[]> Precious() => new[]
    {
        @"AppData\Roaming\Microsoft\Teams\desktop-config.json", @"AppData\Roaming\Microsoft\Teams\Local Storage\leveldb\000003.log",
        @"AppData\Roaming\Microsoft\Teams\Backgrounds\Uploads\mine.jpg",
        @"AppData\Roaming\Spotify\prefs", @"AppData\Local\Spotify\Users\someone-user\local-files.bnk", @"AppData\Local\Spotify\Storage\offline.file",
        @"AppData\Roaming\NuGet\NuGet.Config", @".nuget\NuGet.Config", @".npmrc", @"AppData\Roaming\npm\node_modules\tool\index.js",
        @"AppData\Local\Arduino15\preferences.txt", @"Documents\Arduino\blink\blink.ino", @"Documents\App\packages\own.cs",
        @"source\repos\App\node_modules\x\index.js", @"Downloads\old-letter.pdf",
    }.Select(p => Make(p)).ToDictionary(p => p, File.ReadAllBytes);

    private List<PlannedFile> Plan(params string[] ids) => PlanBuilder.Files(ids.Select(Place).ToList(), Tokens, DateTimeOffset.Now).ToList();

    private CleanupPlan Batch(RemoveWay way, IReadOnlyList<PlannedFile> files)
    {
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, way == RemoveWay.HoldingArea ? HoldDrive : null, files, DateTimeOffset.Now, Confirmed: true);
        if (way == RemoveWay.HoldingArea) _batches.Add(plan.Id);
        return plan;
    }

    private BatchResult Run(CleanupPlan plan, SafetyGuard? guard = null) => new ActionRunner(new FileActions(new ShellRecycleBin()), _log, guard ?? Guard()).Run(plan);

    private void HoldAndRestore(IReadOnlyList<PlannedFile> files)
    {
        var before = files.ToDictionary(f => f.Path, f => (Bytes: File.ReadAllBytes(f.Path), Written: File.GetLastWriteTimeUtc(f.Path)));
        var store = new HoldingStore(_log, Path.Join(_root, "holding"), holdDrives: () => [HoldDrive!]);
        var plan = Batch(RemoveWay.HoldingArea, files);
        Assert.True(store.Begin(plan));
        var result = Run(plan);
        Assert.True(store.Finish(result, HoldDrive!, plan.Made));
        Assert.Equal(files.Count, result.Count(Outcome.Done));
        Assert.All(before.Keys, p => Assert.False(File.Exists(p), p));
        var back = store.Restore(Assert.Single(store.Batches(), b => b.BatchId == plan.Id), RestoreConflict.KeepBoth);
        Assert.All(back, r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.All(before, b =>
        {
            Assert.Equal(b.Value.Bytes, File.ReadAllBytes(b.Key));
            Assert.Equal(b.Value.Written, File.GetLastWriteTimeUtc(b.Key));
        });
    }

    // Requirement: CHK-04, NEV-01, HLD-02
    [Theory]
    [MemberData(nameof(WholePlaces))]
    public void CHK_04_a_place_plans_exactly_its_own_files_and_they_come_back_from_holding(string id)
    {
        var precious = Precious();
        var cache = Fill(id);
        var files = Plan(id);
        Assert.Equal(cache.Order(StringComparer.OrdinalIgnoreCase), files.Select(f => f.Path).Order(StringComparer.OrdinalIgnoreCase));
        Assert.All(files, f => Assert.Null(Guard().Refuse(f)));
        if (HoldDrive is not null) HoldAndRestore(files);
        Assert.All(precious, p => Assert.Equal(p.Value, File.ReadAllBytes(p.Key)));
    }

    /// <summary>All four at once for good: nothing beside them goes, and the log names every file.</summary>
    // Requirement: CHK-04, NEV-01, ACT-09
    [Fact]
    public void CHK_04_deleting_for_good_takes_the_caches_only_and_is_logged()
    {
        var precious = Precious();
        var cache = Whole.SelectMany(Fill).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var files = Plan(Whole);
        Assert.Equal(cache.Count, files.Count); // no file twice either
        var result = Run(Batch(RemoveWay.Permanent, files));
        Assert.Equal(cache.Count, result.Count(Outcome.Done));
        Assert.All(cache, f => Assert.False(File.Exists(f), f));
        Assert.All(precious, p => Assert.Equal(p.Value, File.ReadAllBytes(p.Key)));
        var log = string.Join('\n', _log.ReadAll()).Replace(@"\\", @"\", StringComparison.Ordinal); // JSON doubles each backslash
        Assert.All(cache, f => Assert.Contains(f, log, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The app was not closed: its open file stays whole and is reported, the rest goes.</summary>
    // Requirement: CHK-04, ACT-02
    [Theory]
    [InlineData("teams-cache")]
    [InlineData("spotify-cache")]
    public void CHK_04_a_file_the_open_app_uses_stays(string id)
    {
        var cache = Fill(id);
        var files = Plan(id);
        Assert.Equal(cache.Count, files.Count);
        using (new FileStream(cache[0], FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var result = Run(Batch(RemoveWay.Permanent, files));
            Assert.Equal(1, result.Count(Outcome.SkippedInUse));
            Assert.Equal(cache.Count - 1, result.Count(Outcome.Done));
        }
        Assert.Equal(cache[0], Assert.Single(cache, File.Exists), ignoreCase: true);
    }

    /// <summary>On this PC: the real guard lets the four places through, and an old download only when the user ticked it.
    /// Only paths are judged; nothing is touched.</summary>
    // Requirement: CHK-01, CHK-03, CHK-04
    [Fact]
    public void CHK_04_the_guard_of_this_PC_allows_the_places_and_only_ticked_downloads()
    {
        var guard = Protection.Guard();
        var tokens = CleanupProbe.Tokens();
        foreach (var place in Whole.Select(Place))
        {
            Assert.True(PlanBuilder.CanPlan(place), place.Id);
            foreach (var pattern in place.Paths)
            {
                var folder = Regex.Replace(pattern, @"\{(\w+)\}", m => tokens[m.Groups[1].Value]).Replace("*", "Qz", StringComparison.Ordinal);
                Assert.True(guard.Refuse(new PlannedFile(Path.Join(folder, "f_000001"), 1, DateTime.UnixEpoch, place.Id, folder)) is null, folder);
            }
        }
        var downloads = tokens["Downloads"];
        var file = new PlannedFile(Path.Join(downloads, "setup.exe"), 1, DateTime.UnixEpoch, CleanupCatalog.OldDownloads, downloads);
        Assert.NotNull(guard.Refuse(file));
        Assert.Null(guard.Refuse(file with { UserChose = true }));
    }

    private IReadOnlyList<PlannedFile> OldDownloads(SafetyGuard guard) => YourFilesPlanner.Plan([Place(CleanupCatalog.OldDownloads)], Tokens, Now, guard,
        userFolders: [Downloads, Path.Join(User, "Documents")], installed: [], mainFolders: []).Files;

    /// <summary>90 days, sub-folders too; files outside Downloads, in OneDrive or behind a link never.</summary>
    // Requirement: CHK-03, ACT-07
    [Fact]
    public void CHK_03_only_old_files_in_Downloads_are_offered_each_with_size_and_date()
    {
        var old = Make(@"Downloads\setup.exe", 91);
        var deep = Make(@"Downloads\Trip\Day 1\photo.jpg", 400);
        Make(@"Downloads\recent.zip", 89);
        Make(@"Downloads\Trip\today.txt", 0);
        Make(@"Downloads\OneDrive\cloud.pdf", 400);
        Make(@"Documents\letter.docx", 400);
        var secret = Make(@"Elsewhere\own.txt", 400);
        try { Directory.CreateSymbolicLink(Path.Join(Downloads, "link"), Path.GetDirectoryName(secret)!); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && Environment.GetEnvironmentVariable("CI") is null) { } // a PC without the right to make links

        // A cloud folder inside Downloads is left out, the files beside it are offered. A protected folder there (OneDrive itself)
        // makes the guard refuse the whole place, as everywhere: nothing is offered, and the row says so.
        var cloud = Path.Join(Downloads, "OneDrive");
        Assert.Empty(OldDownloads(Guard(cloud)));
        var guard = new SafetyGuard([], [User], personal: [Path.Join(User, "Documents"), Downloads], cloud: [cloud]);
        var files = OldDownloads(guard);
        Assert.Equal(new[] { old, deep }.Order(), files.Select(f => f.Path).Order());
        Assert.All(files, f =>
        {
            Assert.True(f.UserChose);
            Assert.Equal(CleanupCatalog.OldDownloads, f.PlaceId);
            Assert.Equal(new FileInfo(f.Path).Length, f.Size);
            Assert.True(new FileActions(new ShellRecycleBin()).Unchanged(f), "the planned date is what the removal checks");
            Assert.Null(guard.Refuse(f));
        });
    }

    /// <summary>A file saved today often carries the date its maker gave it: it is new here, so it is not offered.</summary>
    // Requirement: CHK-03
    [Fact]
    public void CHK_03_a_file_downloaded_today_with_an_old_date_is_not_offered()
    {
        Make(@"Downloads\driver.zip", daysOld: 900, createdDaysAgo: 0);
        var old = Make(@"Downloads\old.zip", 900);
        Assert.Equal(old, Assert.Single(OldDownloads(Guard())).Path);
    }

    /// <summary>Asked for as a whole, Downloads gives nothing: only the user's ticks may choose there.</summary>
    // Requirement: CHK-03, NEV-01
    [Fact]
    public void CHK_03_old_downloads_never_go_as_a_whole()
    {
        Make(@"Downloads\setup.exe", 400);
        Assert.NotEmpty(OldDownloads(Guard()));
        var place = Place(CleanupCatalog.OldDownloads);
        Assert.False(PlanBuilder.CanPlan(place));
        Assert.Throws<ArgumentException>(() => Plan(CleanupCatalog.OldDownloads)); // refused outright, not only empty
    }

    /// <summary>One of three ticked: only that one goes and comes back; one used again after the review stays.</summary>
    // Requirement: CHK-04, REV-02, REV-03, HLD-02
    [Fact]
    public void CHK_04_a_ticked_download_goes_alone_and_comes_back()
    {
        var ticked = Make(@"Downloads\Trip\film.mp4", 400);
        var other = Make(@"Downloads\Trip\own notes.txt", 400);
        var used = Make(@"Downloads\list.xlsx", 400);
        var files = OldDownloads(Guard());
        Assert.Equal(3, files.Count);
        if (HoldDrive is not null) HoldAndRestore([files.Single(f => f.Path == ticked)]);

        File.AppendAllText(used, "edited after the review");
        var result = Run(Batch(RemoveWay.Permanent, files.Where(f => f.Path != other).ToList()));
        Assert.Equal(1, result.Count(Outcome.Done));
        Assert.False(File.Exists(ticked));
        Assert.True(File.Exists(other) && File.Exists(used));
    }
}
