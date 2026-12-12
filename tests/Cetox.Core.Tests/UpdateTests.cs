using Cetox.Core.Updates;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Safer updates (inbox 17, D-048).</summary>
public sealed class UpdateTests
{
    private sealed class FakeFeed(UpdateOffer? offer) : IUpdateFeed
    {
        public List<string> Calls { get; } = [];

        public Task<UpdateOffer?> FindAsync()
        {
            Calls.Add("find");
            return Task.FromResult(offer);
        }

        public Task DownloadAsync(UpdateOffer o)
        {
            Calls.Add("download " + o.Version);
            return Task.CompletedTask;
        }

        public void ApplyAndRestart(UpdateOffer o) => Calls.Add("apply " + o.Version);
    }

    [Fact]
    public async Task Checking_never_downloads_and_only_Update_now_installs()
    {
        var feed = new FakeFeed(new UpdateOffer("0.9.0", "## 0.9.0\n- New"));
        var flow = new UpdateFlow(feed, "0.5.1");
        await flow.CheckAsync();
        await flow.CheckAsync();
        Assert.Equal(["find", "find"], feed.Calls);
        Assert.False(flow.OfferIsNotNewer);
        Assert.Null(await flow.InstallAsync(olderConfirmed: false));
        Assert.Equal(["find", "find", "download 0.9.0", "apply 0.9.0"], feed.Calls);
    }

    [Theory]
    [InlineData("0.5.0")]
    [InlineData("0.5.1")]
    [InlineData("0.5.1-beta.3")]
    public async Task An_older_or_the_same_version_needs_its_own_yes(string offered)
    {
        var feed = new FakeFeed(new UpdateOffer(offered, null));
        var flow = new UpdateFlow(feed, "0.5.1");
        await flow.CheckAsync();
        Assert.True(flow.OfferIsNotNewer);
        Assert.Equal(InstallRefusal.OlderNeedsConfirmation, await flow.InstallAsync(olderConfirmed: false));
        Assert.Equal(["find"], feed.Calls); // nothing downloaded
        Assert.Null(await flow.InstallAsync(olderConfirmed: true));
        Assert.Contains("apply " + offered, feed.Calls);
    }

    [Fact]
    public async Task Nothing_offered_installs_nothing()
    {
        var feed = new FakeFeed(null);
        var flow = new UpdateFlow(feed, "0.5.1");
        Assert.Equal(InstallRefusal.NothingOffered, await flow.InstallAsync(olderConfirmed: true));
        await flow.CheckAsync();
        Assert.Equal(InstallRefusal.NothingOffered, await flow.InstallAsync(olderConfirmed: true));
        Assert.Equal(["find"], feed.Calls);
    }

    [Theory]
    [InlineData("0.9.0", "0.5.1", true)]
    [InlineData("0.10.0", "0.9.0", true)]
    [InlineData("1.0.0", "1.0.0-rc.1", true)]
    [InlineData("1.0.0-rc.2", "1.0.0-rc.1", true)]
    [InlineData("0.5.1", "0.5.1", false)]
    [InlineData("0.5.0", "0.5.1", false)]
    [InlineData("1.0.0-rc.1", "1.0.0", false)]
    [InlineData("0.5.1.0", "0.5.1", false)]
    public void Versions_compare_by_number_not_by_text(string offered, string running, bool newer) =>
        Assert.Equal(newer, UpdateRules.IsNewer(offered, running));

    [Fact]
    public void Notes_are_plain_text_and_limited()
    {
        Assert.Null(UpdateRules.NotesForBanner(null));
        Assert.Null(UpdateRules.NotesForBanner("  \n "));
        Assert.Equal("0.9.0\n- Safer updates: see SECURITY.md here.",
            UpdateRules.NotesForBanner("## 0.9.0\r\n- **Safer updates:** see `SECURITY.md` [here](https://example.org)."));
        var longNotes = string.Join("\n", Enumerable.Range(0, 2000).Select(i => $"- line {i}"));
        var shown = UpdateRules.NotesForBanner(longNotes)!;
        Assert.True(shown.Length <= UpdateRules.MaxNotes + 2);
        Assert.EndsWith("\n…", shown, StringComparison.Ordinal);
    }

    /// <summary>Nothing installs on quit: the Velopack calls that apply an update when Cetox exits are never used.</summary>
    [Fact]
    public void Nothing_in_the_source_installs_an_update_on_quit()
    {
        var root = AppContext.BaseDirectory;
        while (root is not null && !File.Exists(Path.Combine(root, "Directory.Build.props"))) root = Path.GetDirectoryName(root);
        if (root is null) return; // not run from the repository
        var forbidden = new[] { "ApplyUpdatesAndExit", "WaitExitThenApplyUpdates", "ApplyUpdatesAndRestartOnExit" };
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            foreach (var word in forbidden) Assert.DoesNotContain(word, text, StringComparison.Ordinal);
        }
    }
}
