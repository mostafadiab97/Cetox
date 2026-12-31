using System.Diagnostics;
using Cetox.Core.Updates;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>UPD-07: a check for updates is answered within 20 seconds, or Cetox says that it could not check.
/// Written from the requirement, before the code (D-079).</summary>
public sealed class UpdateCheckRequirementTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(150);

    /// <summary>Far more than <see cref="Limit"/> (a busy build machine), far less than "never".</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly UpdateOffer Newer = new("0.17.0", "- New");

    private sealed class Feed(Func<CancellationToken, Task<UpdateOffer?>> find) : IUpdateFeed
    {
        public int Downloads { get; private set; }

        public Task<UpdateOffer?> FindAsync(CancellationToken cancel = default) => find(cancel);

        public Task DownloadAsync(UpdateOffer offer, IProgress<int>? progress = null)
        {
            Downloads++;
            return Task.CompletedTask;
        }

        public void ApplyAndRestart(UpdateOffer offer)
        {
        }
    }

    private static TaskCompletionSource<UpdateOffer?> Pending() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The check ends with "no answer in time"; a check that hangs fails here instead of hanging the build.</summary>
    private static async Task GivesUp(UpdateFlow flow)
    {
        var check = flow.CheckAsync();
        Assert.True(await Task.WhenAny(check, Task.Delay(Patience)) == check, "the check never ended");
        var error = await Assert.ThrowsAnyAsync<Exception>(() => check);
        Assert.IsType<TimeoutException>(error);
        Assert.Equal(UpdateProblem.TimedOut, UpdateErrors.Classify(error));
    }

    /// <summary>UPD-07: the limit Cetox uses by itself is at most the promised 20 seconds, and leaves a slow line a chance.</summary>
    [Fact]
    public void UPD_07_the_limit_is_at_most_20_seconds() =>
        Assert.InRange(UpdateFlow.CheckLimit, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(20));

    /// <summary>UPD-07: an answer that never comes, from a feed that stops when it is told to.</summary>
    [Fact]
    public async Task UPD_07_no_answer_ends_with_a_time_out_and_the_question_is_called_off()
    {
        var calledOff = Pending();
        var flow = new UpdateFlow(new Feed(async cancel =>
        {
            using var told = cancel.Register(() => calledOff.TrySetResult(null));
            await Task.Delay(Timeout.Infinite, cancel);
            return Newer;
        }), "0.16.0", checkLimit: Limit);
        await GivesUp(flow);
        Assert.Null(flow.Offer);
        Assert.True(await Task.WhenAny(calledOff.Task, Task.Delay(Patience)) == calledOff.Task, "the feed was never told to stop");
    }

    /// <summary>UPD-07: the same with a feed that does not listen when it is told to stop.</summary>
    [Fact]
    public async Task UPD_07_a_feed_that_ignores_stopping_cannot_hold_the_answer_up()
    {
        var never = Pending();
        var flow = new UpdateFlow(new Feed(_ => never.Task), "0.16.0", checkLimit: Limit);
        await GivesUp(flow);
        Assert.Null(flow.Offer);
    }

    /// <summary>UPD-07: a feed that works on the caller's own thread (a slow name or proxy look-up) must not hold up the
    /// answer, nor the window that asked.</summary>
    [Fact]
    public async Task UPD_07_a_feed_that_blocks_its_caller_cannot_hold_the_answer_up()
    {
        using var release = new ManualResetEventSlim();
        var flow = new UpdateFlow(new Feed(_ =>
        {
            release.Wait(TimeSpan.FromSeconds(3), CancellationToken.None);
            return Task.FromResult<UpdateOffer?>(Newer);
        }), "0.16.0", checkLimit: Limit);
        try
        {
            var watch = Stopwatch.StartNew();
            var check = flow.CheckAsync();
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"the caller was held for {watch.Elapsed}");
            await Assert.ThrowsAsync<TimeoutException>(() => check);
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>UPD-07, NEV-06: Cetox said that it could not check; an answer after that is not quietly turned into an offer.</summary>
    [Fact]
    public async Task UPD_07_a_late_answer_does_not_become_an_offer()
    {
        var late = Pending();
        var feed = new Feed(_ => late.Task);
        var flow = new UpdateFlow(feed, "0.16.0", checkLimit: Limit);
        await GivesUp(flow);
        late.SetResult(Newer);
        await Task.Delay(200);
        Assert.Null(flow.Offer);
        Assert.Equal(InstallRefusal.NothingOffered, await flow.InstallAsync(olderConfirmed: true));
        Assert.Equal(0, feed.Downloads);
    }

    /// <summary>UPD-07: after a time-out the user presses the button again; the second answer counts, the late first one does not.</summary>
    [Fact]
    public async Task UPD_07_a_second_check_works_and_a_late_first_answer_does_not_replace_it()
    {
        var late = Pending();
        var asked = 0;
        var flow = new UpdateFlow(new Feed(_ => ++asked == 1 ? late.Task : Task.FromResult<UpdateOffer?>(Newer)), "0.16.0", checkLimit: Limit);
        await GivesUp(flow);
        Assert.Equal(Newer, await flow.CheckAsync());
        late.SetResult(new UpdateOffer("0.16.5", null));
        await Task.Delay(200);
        Assert.Equal(Newer, flow.Offer);
    }

    /// <summary>UPD-07: an error before the limit is told at once and as what it is, not as a time-out.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UPD_07_an_error_before_the_limit_is_passed_on_at_once(bool atOnce)
    {
        var flow = new UpdateFlow(new Feed(async _ =>
        {
            if (!atOnce) await Task.Delay(20, CancellationToken.None);
            throw new HttpRequestException("no such host");
        }), "0.16.0", checkLimit: TimeSpan.FromSeconds(20));
        var watch = Stopwatch.StartNew();
        await Assert.ThrowsAsync<HttpRequestException>(flow.CheckAsync);
        Assert.True(watch.Elapsed < Patience, $"took {watch.Elapsed}");
        Assert.Null(flow.Offer);
    }

    /// <summary>UPD-07: a normal answer is given as soon as it is there, not at the end of the limit.</summary>
    [Fact]
    public async Task UPD_07_a_normal_answer_comes_at_once()
    {
        var flow = new UpdateFlow(new Feed(async cancel =>
        {
            await Task.Delay(20, cancel);
            return Newer;
        }), "0.16.0", checkLimit: TimeSpan.FromSeconds(20));
        var watch = Stopwatch.StartNew();
        Assert.Equal(Newer, await flow.CheckAsync());
        Assert.True(watch.Elapsed < Patience, $"took {watch.Elapsed}");
        Assert.Equal(Newer, flow.Offer);
    }

    /// <summary>UPD-07: "nothing newer" is an answer, not a failure.</summary>
    [Fact]
    public async Task UPD_07_nothing_newer_is_an_answer()
    {
        var flow = new UpdateFlow(new Feed(_ => Task.FromResult<UpdateOffer?>(null)), "0.16.0", checkLimit: TimeSpan.FromSeconds(20));
        Assert.Null(await flow.CheckAsync());
        Assert.Null(flow.Offer);
    }

    /// <summary>UPD-07: one question, to the list of the newest release.</summary>
    [Theory]
    [InlineData("alex/tool", "win", "https://github.com/alex/tool/releases/latest/download/releases.win.json")]
    [InlineData("Alex-2/My.Tool", "beta", "https://github.com/Alex-2/My.Tool/releases/latest/download/releases.beta.json")]
    public void UPD_07_the_list_is_asked_from_the_newest_release(string repository, string channel, string expected) =>
        Assert.Equal(expected, UpdateAddresses.Feed(repository, channel));

    /// <summary>UPD-07: the package comes from exactly the version that was offered, even when a newer one appears meanwhile.</summary>
    [Theory]
    [InlineData("0.16.0", "Tool-0.16.0-full.nupkg", "https://github.com/alex/tool/releases/download/v0.16.0/Tool-0.16.0-full.nupkg")]
    [InlineData("1.0.0-rc.1", "Tool-1.0.0-rc.1-full.nupkg", "https://github.com/alex/tool/releases/download/v1.0.0-rc.1/Tool-1.0.0-rc.1-full.nupkg")]
    public void UPD_07_the_package_comes_from_the_offered_version(string version, string file, string expected) =>
        Assert.Equal(expected, UpdateAddresses.Package("alex/tool", version, file));
}
