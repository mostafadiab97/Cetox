using System.Reflection;
using System.Threading;
using Cetox.Core.Updates;
using Velopack;
using Velopack.Sources;

namespace Cetox.App;

public enum UpdateState { NoSource, NotInstalled, UpToDate, Available, Failed }

public sealed record UpdateCheck(UpdateState State, string? Version = null, string? Error = null, string? Notes = null, bool NotNewer = false);

/// <summary>
/// Updates from the GitHub releases of the repository this build came from. Only on the user's request or with their
/// "check at start" choice (NFR-03), and never applied without asking (inbox 17, D-048): checking never downloads, the
/// release notes are shown before "Update now", an older version needs its own yes, and nothing installs on quit
/// (<see cref="UpdateFlow"/>). Velopack checks each download against the size and SHA checksum published with the
/// release before it runs.
/// </summary>
public sealed class Updater
{
    private UpdateFlow? _flow;

    public static string? Repository =>
        typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "UpdateRepository")?.Value is { Length: > 0 } repo ? repo : null;

    private Task<UpdateCheck>? _checking;

    /// <summary>One check at a time: a click while the check at start still runs waits for that one's answer.</summary>
    public Task<UpdateCheck> CheckAsync() => _checking is { IsCompleted: false } running ? running : _checking = CheckOnceAsync();

    private async Task<UpdateCheck> CheckOnceAsync()
    {
        if (Repository is not { } repo) return new(UpdateState.NoSource);
        try
        {
            var feed = new VelopackFeed(repo);
            if (!feed.Manager.IsInstalled) return new(UpdateState.NotInstalled);
            var running = feed.Manager.CurrentVersion?.ToString() ?? AppState.AppVersion;
            var flow = new UpdateFlow(feed, running, () => Cetox.Windows.ActionLock.TryTake()); // never during a cleaning (review R-03)
            if (await flow.CheckAsync().ConfigureAwait(true) is not { } offer) return new(UpdateState.UpToDate);
            _flow = flow; // only an answered check with an offer takes the place of an earlier one
            return new(UpdateState.Available, offer.Version, Notes: UpdateRules.NotesForBanner(offer.NotesMarkdown), NotNewer: flow.OfferIsNotNewer);
        }
        catch (Exception ex)
        {
            // Network down, GitHub unreachable, rate limit: say what happened, never crash (D-015).
            // Windows' own message can name a company's proxy: it goes to the diagnostic log only (review X-09).
            Cetox.Core.Diagnostics.Diag.Problem("update", "check failed", ex);
            return new(UpdateState.Failed, Error: UpdateErrors.Reason(Cetox.Core.Texts.Current, ex));
        }
    }

    /// <summary>"--check-updates" (CI): the check and the download with its checksum, without a window and without installing.</summary>
    public async Task<string> CheckAndDownloadOnlyAsync()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var check = await CheckAsync().ConfigureAwait(true);
        var said = string.Create(Cetox.Core.Texts.EnglishFormat, $"state={check.State} version={check.Version} notes={check.Notes?.Length ?? 0} seconds={watch.Elapsed.TotalSeconds:0.0}");
        if (_flow is not null) said += " downloaded=" + await _flow.DownloadOnlyAsync().ConfigureAwait(true);
        return said;
    }

    /// <summary>Only from the user's "Update now" (and, for an older version, its own yes). Null: Cetox restarts.</summary>
    public async Task<string?> DownloadAndRestartAsync(bool olderConfirmed, IProgress<int>? progress = null)
    {
        if (_flow is null) return null;
        try
        {
            return await _flow.InstallAsync(olderConfirmed, progress).ConfigureAwait(true) switch
            {
                null => null,
                InstallRefusal.OlderNeedsConfirmation => Cetox.Core.Texts.Current.UpdateOlderNotConfirmed,
                InstallRefusal.Busy => Cetox.Core.Texts.Current.UpdateBusy,
                _ => Cetox.Core.Texts.Current.UpdateNothingOffered,
            };
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("update", "download or restart failed", ex);
            return UpdateErrors.Reason(Cetox.Core.Texts.Current, ex);
        }
    }

    /// <summary>Velopack behind the one door. Only newer versions are asked for (no downgrade, no pre-releases).</summary>
    private sealed class VelopackFeed(string repo) : IUpdateFeed
    {
        private UpdateInfo? _info;

        private readonly LatestReleaseSource _source = new(repo);
        private UpdateManager? _manager;

        public UpdateManager Manager => _manager ??= new(_source);

        public async Task<UpdateOffer?> FindAsync(CancellationToken cancel = default)
        {
            _source.Cancel = cancel;
            var info = await Manager.CheckForUpdatesAsync().ConfigureAwait(true);
            cancel.ThrowIfCancellationRequested(); // too late: not an offer any more
            _info = info;
            return _info is null ? null : new UpdateOffer(_info.TargetFullRelease.Version.ToString(), _info.TargetFullRelease.NotesMarkdown);
        }

        public async Task DownloadAsync(UpdateOffer offer, IProgress<int>? progress = null)
        {
            if (_info is null) throw new InvalidOperationException("Nothing was offered.");
            await Manager.DownloadUpdatesAsync(_info, p => progress?.Report(p)).ConfigureAwait(true);
        }

        public void ApplyAndRestart(UpdateOffer offer)
        {
            if (_info is null) throw new InvalidOperationException("Nothing was offered.");
            if (System.Windows.Application.Current?.MainWindow is { } window) window.Dispatcher.Invoke(() => WindowPlacing.Remember(window)); // no window is closed here
            Manager.ApplyUpdatesAndRestart(_info);
        }
    }
}
