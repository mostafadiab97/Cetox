namespace Cetox.Windows;

/// <summary>
/// One Cetox window at a time works on files (review 0.5, finding 8): a batch, a restore, a removal and setting things
/// right at start each hold this lock, a file in the user's app folder opened without sharing. A second window that
/// cannot take it does nothing and says so. Windows lets go of the file if Cetox ends in any way.
/// </summary>
public static class ActionLock
{
    public static string DefaultPath =>
        Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "actions.lock");

    /// <summary>The lock, or null when another Cetox window holds it (or the file cannot be made).</summary>
    public static IDisposable? TryTake(string? path = null)
    {
        path ??= DefaultPath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
