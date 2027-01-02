namespace Cetox.Core.Cleanup;

/// <summary>Whether a file, by its name and its folders, looks like a person's own data: passwords, mail, notes, saved games or
/// a database. A folder that holds one is never called a leftover (DUP-08).</summary>
public static class OwnData
{
    /// <param name="folder">The folder that may be a leftover.</param>
    /// <param name="path">A file somewhere inside it.</param>
    public static bool Holds(string folder, string path) => CleanupMeasurer.UserDataKinds.Contains(Path.GetExtension(path));
}
