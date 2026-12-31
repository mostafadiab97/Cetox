namespace Cetox.Core.Updates;

/// <summary>Where Cetox asks for updates (UPD-07): one question to the newest release instead of one to each of the last ten.</summary>
public static class UpdateAddresses
{
    /// <summary>The list published with the newest release: version, notes, size and checksums of the package.</summary>
    /// <param name="repository">"owner/name" on GitHub.</param>
    public static string Feed(string repository, string channel) => $"https://github.com/{repository}/releases/latest/download/releases.{channel}.json";

    /// <summary>The package itself, from the release of exactly that version (a newer release may appear meanwhile).</summary>
    public static string Package(string repository, string version, string fileName) =>
        $"https://github.com/{repository}/releases/download/v{version}/{fileName}";
}
