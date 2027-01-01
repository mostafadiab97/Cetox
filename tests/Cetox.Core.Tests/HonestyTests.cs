using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The words promise only what exists (review F-01, F-02, F-08, F-14; owner's decision D-059).</summary>
public sealed class HonestyTests
{
    private static string Source(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Join([dir!.FullName, .. parts]));
    }

    /// <summary>Every place either can be removed through a review, or says why not on its row.</summary>
    // Requirement: LOK-06
    [Fact]
    public void Every_place_is_removable_or_says_why_not()
    {
        foreach (var loc in CleanupCatalog.All)
        {
            var why = CleanupWays.WhyNot(loc);
            Assert.True(CleanupWays.Removable(loc) ^ why is not null, loc.Id);
            if (why is null) continue;
            var text = Texts.English.NoTickWhy(why);
            Assert.False(string.IsNullOrWhiteSpace(text), loc.Id);
            Assert.NotEqual("Cetox only lists this.", text); // every place Cetox does not remove has its own reason
        }
    }

    // Requirement: LOK-06
    [Theory]
    [InlineData(CleanupCatalog.RecycleBin, WindowsWay.RecycleBin)]
    [InlineData(CleanupCatalog.OldDownloads, WindowsWay.None)] // offered file by file since 0.17.0 (CHK-03)
    [InlineData(CleanupCatalog.OneDrive, WindowsWay.StorageSettings)]
    [InlineData("windows-old", WindowsWay.StorageSettings)]
    [InlineData("hibernation-file", WindowsWay.None)]
    [InlineData("spotify-cache", WindowsWay.None)]
    public void Places_Cetox_does_not_remove_point_to_Windows_own_way_where_there_is_one(string id, WindowsWay way) =>
        Assert.Equal(way, CleanupWays.Way(CleanupCatalog.All.Single(l => l.Id == id)));

    /// <summary>Review D-14: the holding sentence names the drives that get space, and says when none does.</summary>
    [Fact]
    public void The_holding_sentence_names_only_drives_that_get_space()
    {
        Assert.Contains("the space on C:, E: comes free now", Texts.English.WayHolding("D:", "C:, E:", 7), StringComparison.Ordinal);
        var none = Texts.English.WayHolding("D:", "", 7);
        Assert.Contains("frees no space", none, StringComparison.Ordinal);
        Assert.DoesNotContain("comes free now", none, StringComparison.Ordinal);
    }

    /// <summary>Review F-07: "Measuring failed … press Refresh" only where measuring happens and a Refresh button is.</summary>
    [Fact]
    public void The_measuring_error_is_used_only_where_there_is_a_Refresh_button()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        var users = Directory.GetFiles(Path.Join(dir!.FullName, "src", "Cetox.App"), "*.cs", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains("MeasureFailed(", StringComparison.Ordinal))
            .Select(Path.GetFileName).Order().ToList();
        Assert.Equal(["RunningPage.xaml.cs"], users);
    }

    [Theory]
    [InlineData("later version")]
    [InlineData("comes later")]
    [InlineData("changed nothing. Please")]
    [InlineData("your bug report")]
    [InlineData("sends nothing anywhere")]
    public void No_text_promises_what_does_not_exist(string phrase) =>
        Assert.DoesNotContain(phrase, Source("src", "Cetox.Core", "Texts.cs"), StringComparison.OrdinalIgnoreCase);
}

/// <summary>Inbox 66 (D-048): Velopack's start never installs a downloaded update by itself.</summary>
public sealed class UpdateNeverInstallsByItselfTests
{
    [Fact]
    public void Velopack_is_told_not_to_apply_an_update_at_start()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var program = File.ReadAllText(Path.Join(dir.FullName, "src", "Cetox.App", "Program.cs"));
        var chain = program[program.IndexOf("VelopackApp.Build()", StringComparison.Ordinal)..];
        chain = chain[..chain.IndexOf(".Run();", StringComparison.Ordinal)];
        Assert.Contains(".SetAutoApplyOnStartup(false)", chain, StringComparison.Ordinal);
        Assert.Equal(1, program.Split("VelopackApp.Build()").Length - 1); // one start-up, no second chain without it
    }
}

/// <summary>Inbox 67: the startup switch for everyone never says "deleting".</summary>
public sealed class StartupWordsTests
{
    [Fact]
    public void Turning_off_for_everyone_does_not_speak_of_deleting()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        var page = File.ReadAllText(Path.Join(dir!.FullName, "src", "Cetox.App", "Pages", "StartupPage.xaml.cs"));
        Assert.DoesNotContain("t.AdminWaiting;", page, StringComparison.Ordinal);
        Assert.DoesNotContain("delet", Texts.English.AdminWaitingSwitch.Replace("Nothing is deleted", "", StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_report_never_claims_nothing_was_removed() // inbox 67: wrong after a cleaning
        => Assert.DoesNotContain("nothing was removed", Texts.English.CleanupReportHeading, StringComparison.OrdinalIgnoreCase);
}
