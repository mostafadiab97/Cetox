using System.IO.Enumeration;
using System.Text.RegularExpressions;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>CHK-01 to CHK-04: which "Check first" places can be removed, what that costs, and that old downloads are only
/// offered file by file. Written from the requirements, before the code (D-079).</summary>
public sealed class CheckFirstRequirementTests
{
    private static readonly string[] Whole = ["teams-cache", "spotify-cache", "package-caches", "embedded-tool-caches"];

    private static CleanupLocation Place(string id) => CleanupCatalog.All.Single(l => l.Id == id);

    public static TheoryData<string> WholePlaces => new(Whole);

    /// <summary>It gets a tick box, goes through the same plan as every other place, and never counts as Safe.</summary>
    // Requirement: CHK-01, CHK-04
    [Theory]
    [MemberData(nameof(WholePlaces))]
    public void CHK_01_the_place_can_be_removed_and_is_not_called_Safe(string id)
    {
        var place = Place(id);
        Assert.Equal(CleanupRisk.CheckFirst, place.Risk); // "Tick all Safe places" goes by this
        Assert.True(CleanupWays.Removable(place), "has a tick box");
        Assert.Null(CleanupWays.WhyNot(place));
        Assert.True(PlanBuilder.CanPlan(place), "has a plan");
        Assert.False(CleanupWays.YourFilesPlanned(place), "goes as a whole, not file by file");
    }

    /// <summary>No other "Check first" place became removable on the way; OneDrive keeps Windows' own way.</summary>
    // Requirement: CHK-01
    [Fact]
    public void CHK_01_only_the_decided_places_are_removable_and_OneDrive_is_not()
    {
        string[] byFile = [CleanupCatalog.Leftovers, CleanupCatalog.OldDownloads];
        Assert.Equal(Whole.Order(), CleanupCatalog.All.Where(l => l.Risk == CleanupRisk.CheckFirst && CleanupWays.Removable(l))
            .Select(l => l.Id).Except(byFile).Order());
        var oneDrive = Place(CleanupCatalog.OneDrive);
        Assert.NotNull(CleanupWays.WhyNot(oneDrive));
        Assert.False(PlanBuilder.CanPlan(oneDrive) || CleanupWays.YourFilesPlanned(oneDrive));
        Assert.Equal(WindowsWay.StorageSettings, CleanupWays.Way(oneDrive));
    }

    /// <summary>The costs the entry names: a new download, a slower first start. They stand in the line before the tick.</summary>
    // Requirement: CHK-02
    [Theory]
    [InlineData("teams-cache", "slow")]
    [InlineData("spotify-cache", "download|stream")]
    [InlineData("package-caches", "download")]
    [InlineData("embedded-tool-caches", "download")]
    public void CHK_02_the_words_say_what_the_removal_costs(string id, string cost) =>
        Assert.Matches(new Regex(cost, RegexOptions.IgnoreCase), Texts.English.CleanupPlaces[id].Loss);

    /// <summary>A running Teams or Spotify holds its cache: the user hears that the app is to be closed.</summary>
    // Requirement: CHK-02
    [Theory]
    [InlineData("teams-cache")]
    [InlineData("spotify-cache")]
    public void CHK_02_the_words_say_which_app_to_close(string id)
    {
        var words = Texts.English.CleanupPlaces[id];
        Assert.Matches(new Regex(@"\bclos(e|ed|ing)\b", RegexOptions.IgnoreCase), words.Explain + " " + words.Loss);
    }

    /// <summary>Old downloads have a tick box but no plan as a whole: that would take files the user never ticked.</summary>
    // Requirement: CHK-03
    [Fact]
    public void CHK_03_old_downloads_are_offered_file_by_file_only()
    {
        var place = Place(CleanupCatalog.OldDownloads);
        Assert.True(CleanupWays.Removable(place));
        Assert.Null(CleanupWays.WhyNot(place));
        Assert.True(CleanupWays.YourFilesPlanned(place));
        Assert.False(PlanBuilder.CanPlan(place));
        Assert.NotEqual(CleanupRisk.Safe, place.Risk);
    }

    /// <summary>Things no new download brings back: sign-ins, settings, own pictures, installed tools, own code.</summary>
    private static readonly string[] Precious =
    [
        @"{AppData}\Microsoft\Teams\desktop-config.json", @"{AppData}\Microsoft\Teams\Cookies",
        @"{AppData}\Microsoft\Teams\Local Storage\leveldb\000003.log", @"{AppData}\Microsoft\Teams\Backgrounds\Uploads\mine.jpg",
        @"{AppData}\Spotify\prefs", @"{AppData}\Spotify\Users\someone-user\local-files.bnk", @"{LocalAppData}\Spotify\Users\someone-user\prefs",
        @"{AppData}\NuGet\NuGet.Config", @"{UserProfile}\.nuget\NuGet.Config", @"{UserProfile}\.npmrc", @"{AppData}\npm\node_modules\tool\index.js",
        @"{AppData}\pip\pip.ini", @"{UserProfile}\.m2\settings.xml", @"{UserProfile}\.gradle\gradle.properties",
        @"{UserProfile}\.cargo\credentials.toml", @"{UserProfile}\.cargo\bin\tool.exe",
        @"{LocalAppData}\Arduino15\preferences.txt", @"{UserProfile}\Documents\Arduino\blink\blink.ino", @"{UserProfile}\Documents\Arduino\libraries\Mine\Mine.cpp",
        @"{UserProfile}\.platformio\lib\Mine\Mine.cpp", @"{UserProfile}\STM32CubeIDE\workspace\app\main.c",
        @"{UserProfile}\source\repos\App\packages\own.cs", @"{UserProfile}\source\repos\App\node_modules\x\index.js",
    ];

    // Requirement: CHK-04, NEV-01
    [Theory]
    [MemberData(nameof(WholePlaces))]
    public void CHK_04_no_place_reaches_settings_sign_ins_or_own_work(string id)
    {
        static string[] Parts(string path) => path.Replace("{LocalAppData}", @"{UserProfile}\AppData\Local", StringComparison.OrdinalIgnoreCase)
            .Replace("{AppData}", @"{UserProfile}\AppData\Roaming", StringComparison.OrdinalIgnoreCase).Split('\\', StringSplitOptions.RemoveEmptyEntries);
        var place = Place(id);
        Assert.NotEmpty(place.Paths);
        Assert.All(place.Paths, p => Assert.Matches(@"^\{(UserProfile|AppData|LocalAppData)\}\\[^*]", p)); // in the user's own folder, never all of it
        foreach (var folder in place.Paths.Select(Parts))
            foreach (var file in Precious)
            {
                var parts = Parts(file);
                var inside = folder.Length < parts.Length && folder.Zip(parts).All(p => FileSystemName.MatchesSimpleExpression(p.First, p.Second))
                    && (place.FilePattern is null || FileSystemName.MatchesSimpleExpression(place.FilePattern, parts[^1]));
                Assert.False(inside, $"{string.Join('\\', folder)} holds {file}");
            }
    }
}
