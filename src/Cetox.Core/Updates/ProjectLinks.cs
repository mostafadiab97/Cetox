using System.Text.RegularExpressions;

namespace Cetox.Core.Updates;

/// <summary>
/// The project's public pages, made from the update source the build was given ("owner/repo", passed in by CI and
/// never written into a file, D-063). Only a plain GitHub owner and name make a link; anything else gives none, so a
/// strange value can never open a page Cetox did not mean. Links are opened only when the user clicks.
/// </summary>
public static partial class ProjectLinks
{
    [GeneratedRegex("^[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})/(?!\\.{1,2}$)[A-Za-z0-9._-]{1,100}$", RegexOptions.CultureInvariant)]
    private static partial Regex RepoPattern();

    private static string? Base(string? repository) =>
        repository is { } r && RepoPattern().IsMatch(r) && !r.Contains("..", StringComparison.Ordinal) ? "https://github.com/" + r : null;

    /// <summary>The public page for a new problem report (D-063).</summary>
    public static string? NewIssue(string? repository) => Base(repository) is { } b ? b + "/issues/new" : null;

    /// <summary>The list of versions with their notes.</summary>
    public static string? Releases(string? repository) => Base(repository) is { } b ? b + "/releases" : null;

    /// <summary>The website, served by GitHub Pages from the same repository.</summary>
    public static string? Website(string? repository) =>
        Base(repository) is null ? null : $"https://{repository![..repository!.IndexOf('/')].ToLowerInvariant()}.github.io/{repository[(repository.IndexOf('/') + 1)..]}/";
}
