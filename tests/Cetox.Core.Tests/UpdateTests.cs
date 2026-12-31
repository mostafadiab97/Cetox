using Cetox.Core.Updates;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Safer updates (inbox 17, D-048).</summary>
public sealed class UpdateTests
{
    private sealed class FakeFeed(UpdateOffer? offer) : IUpdateFeed
    {
        public List<string> Calls { get; } = [];

        public Task<UpdateOffer?> FindAsync(CancellationToken cancel = default)
        {
            Calls.Add("find");
            return Task.FromResult(offer);
        }

        public bool Fail { get; set; }

        public Task DownloadAsync(UpdateOffer o, IProgress<int>? progress = null)
        {
            Calls.Add("download " + o.Version);
            progress?.Report(50);
            progress?.Report(100);
            return Fail ? throw new IOException("network gone") : Task.CompletedTask;
        }

        public bool FailApply { get; set; }

        public void ApplyAndRestart(UpdateOffer o)
        {
            Calls.Add("apply " + o.Version);
            if (FailApply) throw new InvalidOperationException("no installer");
        }
    }

    // Requirement: UPD-01, UPD-02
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

    // Requirement: UPD-03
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

    /// <summary>Review D-01, R-03, F-11: never while a cleaning, restore or removal runs; the lock is held through the
    /// download and let go when it fails; progress reaches the window.</summary>
    // Requirement: UPD-04
    [Fact]
    public async Task No_update_while_files_are_being_worked_on_and_progress_is_reported()
    {
        var feed = new FakeFeed(new UpdateOffer("0.12.0", null));
        var held = false;
        var flow = new UpdateFlow(feed, "0.11.0", () => held ? null : new Gate(() => held = false, () => held = true));
        await flow.CheckAsync();
        held = true; // a cleaning holds the lock
        Assert.Equal(InstallRefusal.Busy, await flow.InstallAsync(olderConfirmed: false));
        Assert.Equal(["find"], feed.Calls); // nothing downloaded
        held = false;
        feed.Fail = true;
        await Assert.ThrowsAsync<IOException>(() => flow.InstallAsync(olderConfirmed: false));
        Assert.False(held, "a failed download lets go of the lock");
        feed.Fail = false;
        feed.FailApply = true; // installing fails after the download: the lock is let go too (review 0.12, 1)
        await Assert.ThrowsAsync<InvalidOperationException>(() => flow.InstallAsync(olderConfirmed: false));
        Assert.False(held, "a failed install lets go of the lock");
        feed.FailApply = false;
        var seen = new List<int>();
        Assert.Null(await flow.InstallAsync(olderConfirmed: false, new SyncProgress(seen.Add)));
        Assert.Equal([50, 100], seen);
        Assert.True(held, "held until Cetox restarts");
    }

    private sealed class Gate : IDisposable
    {
        private readonly Action _release;

        public Gate(Action release, Action take)
        {
            _release = release;
            take();
        }

        public void Dispose() => _release();
    }

    private sealed class SyncProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value) => report(value);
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
    // Requirement: UPD-02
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
