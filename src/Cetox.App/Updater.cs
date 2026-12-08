using System.Reflection;
using Velopack;
using Velopack.Sources;

namespace Cetox.App;

public enum UpdateState { NoSource, NotInstalled, UpToDate, Available, Failed }

public sealed record UpdateCheck(UpdateState State, string? Version = null, string? Error = null);

/// <summary>
/// Updates from the GitHub releases of the repository this build came from. Only on the user's request or with their
/// "check at start" choice (NFR-03), and never applied without asking. Velopack checks each download against the size
/// and SHA checksum published with the release before it runs.
/// </summary>
public sealed class Updater
{
    private UpdateInfo? _pending;

    public static string? Repository =>
        typeof(Updater).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "UpdateRepository")?.Value is { Length: > 0 } repo ? repo : null;

    public async Task<UpdateCheck> CheckAsync()
    {
        if (Repository is not { } repo) return new(UpdateState.NoSource);
        try
        {
            var manager = Manager(repo);
            if (!manager.IsInstalled) return new(UpdateState.NotInstalled);
            _pending = await manager.CheckForUpdatesAsync().ConfigureAwait(true);
            return _pending is null
                ? new(UpdateState.UpToDate)
                : new(UpdateState.Available, _pending.TargetFullRelease.Version.ToString());
        }
        catch (Exception ex)
        {
            // Network down, GitHub unreachable, rate limit: say what happened, never crash (D-015).
            return new(UpdateState.Failed, Error: ex.Message);
        }
    }

    public async Task<string?> DownloadAndRestartAsync()
    {
        if (Repository is not { } repo || _pending is null) return null;
        try
        {
            var manager = Manager(repo);
            await manager.DownloadUpdatesAsync(_pending).ConfigureAwait(true);
            manager.ApplyUpdatesAndRestart(_pending);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static UpdateManager Manager(string repo) =>
        new(new GithubSource("https://github.com/" + repo, accessToken: null, prerelease: false));
}
