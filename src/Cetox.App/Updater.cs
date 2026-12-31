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

    public async Task<UpdateCheck> CheckAsync()
    {
        if (Repository is not { } repo) return new(UpdateState.NoSource);
        try
        {
            var feed = new VelopackFeed(repo);
            if (!feed.Manager.IsInstalled) return new(UpdateState.NotInstalled);
            var running = feed.Manager.CurrentVersion?.ToString() ?? AppState.AppVersion;
            _flow = new UpdateFlow(feed, running, () => Cetox.Windows.ActionLock.TryTake()); // never during a cleaning (review R-03)
            return await _flow.CheckAsync().ConfigureAwait(true) is { } offer
                ? new(UpdateState.Available, offer.Version, Notes: UpdateRules.NotesForBanner(offer.NotesMarkdown), NotNewer: _flow.OfferIsNotNewer)
                : new(UpdateState.UpToDate);
        }
        catch (Exception ex)
        {
            // Network down, GitHub unreachable, rate limit: say what happened, never crash (D-015).
            // Windows' own message can name a company's proxy: it goes to the diagnostic log only (review X-09).
            Cetox.Core.Diagnostics.Diag.Problem("update", "check failed", ex);
            return new(UpdateState.Failed, Error: UpdateErrors.Reason(Cetox.Core.Texts.Current, ex));
        }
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

        public UpdateManager Manager { get; } = new(new GithubSource("https://github.com/" + repo, accessToken: null, prerelease: false));

        public async Task<UpdateOffer?> FindAsync(CancellationToken cancel = default)
        {
            _info = await Manager.CheckForUpdatesAsync().ConfigureAwait(true);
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
