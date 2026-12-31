using System.Net.Http;
using System.Threading;
using Cetox.Core.Updates;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Cetox.App;

/// <summary>
/// Where Velopack asks for updates (UPD-07). Velopack's own GitHub source reads the last ten releases and then the list of
/// each of them, one after the other; a slow answer to any one held up the whole check. This one asks a single question:
/// the list published with the newest release. The package then comes from the release of exactly the offered version, and
/// Velopack checks it against the size and checksum in that list as before. GitHub's "latest" is never a pre-release.
/// </summary>
internal sealed class LatestReleaseSource(string repository) : HttpClientFileDownloader, IUpdateSource
{
    /// <summary>Set for each check: ends the question when the time is over.</summary>
    public CancellationToken Cancel { get; set; }

    public async Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string? appId, string channel, Guid? stagingId = null, VelopackAsset? latestLocalRelease = null)
    {
        using var client = CreateHttpClient(null, 1); // minutes; UpdateFlow's limit is shorter
        return VelopackAssetFeed.FromJson(await client.GetStringAsync(UpdateAddresses.Feed(repository, channel), Cancel).ConfigureAwait(false));
    }

    public Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset releaseEntry, string localFile, Action<int> progress, CancellationToken cancelToken = default) =>
        DownloadFile(UpdateAddresses.Package(repository, releaseEntry.Version.ToString(), releaseEntry.FileName), localFile, progress, null, 30, cancelToken);
}
