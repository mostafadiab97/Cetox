using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Temp files of running tools (inbox 18, Q49 A, D-052).</summary>
public sealed class TempRulesTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "cetox-temprules-" + Guid.NewGuid().ToString("N")[..8]);
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public void Dispose()
    {
        try { Directory.Delete(_temp, true); } catch (IOException) { }
    }

    private string Old(string relative, int bytes = 100)
    {
        var path = Path.Combine(_temp, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        var old = DateTime.UtcNow.AddDays(-5);
        File.SetCreationTimeUtc(path, old);
        File.SetLastWriteTimeUtc(path, old);
        return path;
    }

    private void Age(string folder)
    {
        foreach (var d in Directory.GetDirectories(folder, "*", SearchOption.AllDirectories).Append(folder))
        {
            Directory.SetCreationTimeUtc(d, DateTime.UtcNow.AddDays(-5));
            Directory.SetLastWriteTimeUtc(d, DateTime.UtcNow.AddDays(-5));
        }
    }

    // Requirement: LOK-07
    [Fact]
    public void A_quiet_old_subfolder_is_listed_and_a_busy_one_is_left_alone_as_a_whole()
    {
        var loose = Old("old.tmp");
        var quiet = Old(Path.Combine("quiet-tool", "a.tmp"));
        var recentFolder = Path.Combine(_temp, "busy-tool");
        var busyOld = Old(Path.Combine("busy-tool", "old-but-needed.tmp"));
        File.WriteAllText(Path.Combine(recentFolder, "fresh.tmp"), "now"); // changed just now: the whole folder is in use
        var named = Old(Path.Combine("claude-12345", "session.tmp"));
        Age(Path.Combine(_temp, "quiet-tool"));
        Age(Path.Combine(_temp, "claude-12345"));

        var place = new CleanupLocation("t", CleanupGroup.Temporary, CleanupRisk.Safe, ["{Temp}"], OlderThan: TimeSpan.FromDays(1), QuietSubfolders: true);
        var tokens = new Dictionary<string, string> { ["Temp"] = _temp };
        var running = new[] { "claude", "explorer" };
        var planned = PlanBuilder.Files([place], tokens, Now, running: running).Select(f => f.Path).ToList();

        Assert.Contains(loose, planned);        // single old files: as before
        Assert.Contains(quiet, planned);        // an old sub-folder nobody uses
        Assert.DoesNotContain(busyOld, planned); // something in its folder changed today
        Assert.DoesNotContain(named, planned);   // named after a running program
        var measured = CleanupMeasurer.Measure(place, tokens, Now, running: running);
        Assert.Equal(planned.Count, measured.Files); // the review shows what the look counted
        Assert.Equal(2, measured.FoldersInUse); // said on the page (inbox 105)
    }

    [Fact]
    public void Without_the_rule_a_place_is_walked_as_before()
    {
        var busyOld = Old(Path.Combine("busy-tool", "old.tmp"));
        File.WriteAllText(Path.Combine(_temp, "busy-tool", "fresh.tmp"), "now");
        var place = new CleanupLocation("c", CleanupGroup.Apps, CleanupRisk.Safe, ["{Temp}"], OlderThan: TimeSpan.FromDays(1));
        var planned = PlanBuilder.Files([place], new Dictionary<string, string> { ["Temp"] = _temp }, Now, running: ["busy"]).Select(f => f.Path);
        Assert.Contains(busyOld, planned);
    }

    // Requirement: LOK-07
    [Theory]
    [InlineData("claude-abc", true)]
    [InlineData("Claude", true)]
    [InlineData("VSCodeUserSetup", false)]
    [InlineData("x", false)]
    public void A_name_starting_with_a_running_program_counts(string folder, bool inUse)
    {
        var path = Path.Combine(_temp, folder);
        Directory.CreateDirectory(path);
        Age(path);
        Assert.Equal(inUse, TempRules.InUse(path, Now, ["claude", "x", "Code"]));
    }

    [Fact]
    public void The_user_temp_place_uses_the_rule()
    {
        Assert.True(CleanupCatalog.All.Single(l => l.Id == "user-temp").QuietSubfolders);
    }
}
