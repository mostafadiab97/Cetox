using System.Diagnostics;

namespace Cetox.Windows;

/// <summary>
/// Opens a folder in Explorer (review X-06). The folder is given to Windows' own Explorer by its full path. Handing the
/// bare folder path to the shell instead could start a program of the same name lying beside it ("Photos.bat" next to
/// the folder "Photos"), a known trick on USB sticks and in downloaded archives.
/// </summary>
public static class FolderOpener
{
    /// <summary>How the folder is opened; null when it is not a folder on a full path.</summary>
    public static ProcessStartInfo? Command(string folder)
    {
        if (!Path.IsPathFullyQualified(folder) || folder.Contains('"', StringComparison.Ordinal) || !Directory.Exists(folder)) return null;
        var explorer = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        // Quoted by hand: Explorer reads its own command line, and a comma outside quotes would split the path.
        return new ProcessStartInfo(explorer, "\"" + Path.TrimEndingDirectorySeparator(folder) + "\"") { UseShellExecute = false };
    }

    /// <summary>False when the folder is not there any more. Windows' own errors are thrown for the caller to show.</summary>
    public static bool Open(string folder)
    {
        if (Command(folder) is not { } command) return false;
        Process.Start(command)?.Dispose();
        return true;
    }
}
