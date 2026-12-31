using System.Text.RegularExpressions;

namespace Cetox.Core.Updates;

/// <summary>A newer (or, rarely, older) version the update source offers, with its release notes as published.</summary>
public sealed record UpdateOffer(string Version, string? NotesMarkdown);

/// <summary>The one door to the update source (Velopack in the app, a fake in tests).</summary>
public interface IUpdateFeed
{
    /// <summary>Asks whether a version is offered. Never downloads the package.</summary>
    Task<UpdateOffer?> FindAsync(CancellationToken cancel = default);

    /// <summary>Downloads the offered package (checked by its published size and checksum), reporting 0-100 per cent.</summary>
    Task DownloadAsync(UpdateOffer offer, IProgress<int>? progress = null);

    /// <summary>Installs the downloaded package and restarts Cetox now.</summary>
    void ApplyAndRestart(UpdateOffer offer);
}

public enum InstallRefusal
{
    /// <summary>Nothing was offered (check first).</summary>
    NothingOffered,

    /// <summary>The offered version is not newer than the running one, and the user has not confirmed it separately.</summary>
    OlderNeedsConfirmation,

    /// <summary>A cleaning, restore or removal is running (this window or another): updating would end it in the middle
    /// (review D-01, R-03, F-11).</summary>
    Busy,
}

/// <summary>
/// Safer updates (inbox 17, D-048): checking never downloads; downloading and installing happen only from the user's
/// "Update now" (<see cref="InstallAsync"/>), never on quit; a version that is not newer than the running one needs its
/// own confirmation; the release notes are shown before the click.
/// </summary>
/// <param name="takeLock">The action lock that every cleaning, restore and removal holds (null: one is running). Held from
/// the download until the restart, so no cleaning can start in between; let go if the download fails.</param>
/// <param name="checkLimit">How long a check may take in all (null: <see cref="CheckLimit"/>).</param>
public sealed class UpdateFlow(IUpdateFeed feed, string runningVersion, Func<IDisposable?>? takeLock = null, TimeSpan? checkLimit = null)
{
    /// <summary>UPD-07: a check answers within this time, or says that it could not check.</summary>
    public static readonly TimeSpan CheckLimit = TimeSpan.FromSeconds(20);

    public UpdateOffer? Offer { get; private set; }

    /// <summary>True when the offer is the running version or older: installing it needs a separate yes.</summary>
    public bool OfferIsNotNewer => Offer is not null && !UpdateRules.IsNewer(Offer.Version, runningVersion);

    /// <summary>Asks once. Throws <see cref="TimeoutException"/> when there is no answer within the limit.</summary>
    public async Task<UpdateOffer?> CheckAsync()
    {
        Offer = null;
        var limit = checkLimit ?? CheckLimit;
        using var told = new CancellationTokenSource();
        // On a thread of its own: looking up a proxy or a name can hold the caller, and the window would stand still. Not a
        // shared worker thread: while a look or scan keeps those busy, the question would wait and its time run out.
        var asked = Task.Factory.StartNew(() => feed.FindAsync(told.Token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();
        try
        {
            // The answer of this question only: one that comes after the limit is dropped, never quietly made an offer.
            return Offer = await asked.WaitAsync(limit).ConfigureAwait(true);
        }
        catch (TimeoutException) when (asked.IsCompletedSuccessfully)
        {
            return Offer = await asked.ConfigureAwait(true); // the answer came in the same moment
        }
        catch (TimeoutException) when (!asked.IsCompleted)
        {
            await told.CancelAsync().ConfigureAwait(true);
            _ = asked.ContinueWith(late => late.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default); // seen, not raised
            throw;
        }
    }

    /// <summary>Downloads the offer and checks it, without installing (CI's proof that the addresses are right).</summary>
    public async Task<bool> DownloadOnlyAsync()
    {
        if (Offer is not { } offer) return false;
        await feed.DownloadAsync(offer).ConfigureAwait(true);
        return true;
    }

    /// <summary>Downloads and installs the offer. Null when it went ahead (Cetox restarts); otherwise why not.</summary>
    public async Task<InstallRefusal?> InstallAsync(bool olderConfirmed, IProgress<int>? progress = null)
    {
        if (Offer is not { } offer) return InstallRefusal.NothingOffered;
        if (OfferIsNotNewer && !olderConfirmed) return InstallRefusal.OlderNeedsConfirmation;
        var gate = takeLock is null ? null : takeLock();
        if (takeLock is not null && gate is null) return InstallRefusal.Busy;
        try
        {
            await feed.DownloadAsync(offer, progress).ConfigureAwait(true);
            feed.ApplyAndRestart(offer); // Cetox ends here; Windows lets go of the lock with it
        }
        catch
        {
            gate?.Dispose(); // nothing was installed: cleaning may start again (review 0.12, 1)
            throw;
        }
        return null;
    }
}

public static class UpdateRules
{
    /// <summary>The banner shows at most this many characters of the notes.</summary>
    public const int MaxNotes = 8000;

    /// <summary>Whether <paramref name="offered"/> is a newer version than <paramref name="running"/>: numbers compared
    /// part by part; a version with a "-" suffix (pre-release) is older than the same version without one.</summary>
    public static bool IsNewer(string offered, string running)
    {
        var (a, aPre) = Split(offered);
        var (b, bPre) = Split(running);
        for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            var x = i < a.Length ? a[i] : 0;
            var y = i < b.Length ? b[i] : 0;
            if (x != y) return x > y;
        }
        if (aPre is null) return bPre is not null;      // 1.0.0 is newer than 1.0.0-beta
        if (bPre is null) return false;
        return string.CompareOrdinal(aPre, bPre) > 0;

        static (long[] Numbers, string? Pre) Split(string v)
        {
            var dash = v.IndexOf('-', StringComparison.Ordinal);
            var core = (dash < 0 ? v : v[..dash]).Split('+')[0];
            var numbers = core.Split('.').Select(p => long.TryParse(p, out var n) ? n : 0).ToArray();
            return (numbers, dash < 0 ? null : v[(dash + 1)..]);
        }
    }

    private static readonly Regex Link = new(@"\[([^\]]*)\]\([^)]*\)", RegexOptions.CultureInvariant);
    private static readonly Regex Marks = new(@"(\*\*|__|`|^#{1,6}\s*)", RegexOptions.CultureInvariant | RegexOptions.Multiline);

    /// <summary>The notes as plain text for the banner: links become their text, markdown marks go, at most
    /// <see cref="MaxNotes"/> characters (cut at a line end, with "…"). Null when there are none.</summary>
    public static string? NotesForBanner(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return null;
        var text = Marks.Replace(Link.Replace(markdown.ReplaceLineEndings("\n"), "$1"), "").Trim();
        if (text.Length <= MaxNotes) return text;
        var cut = text.LastIndexOf('\n', MaxNotes);
        return text[..(cut > MaxNotes / 2 ? cut : MaxNotes)].TrimEnd() + "\n…";
    }
}
