namespace Cetox.Core.Reports;

/// <summary>
/// Reports are pasted into chats and tickets, so paths in them hide who the user is and where they work (P-002):
/// the own user folder becomes %USERPROFILE%, any other folder under \Users\ becomes \Users\(user), and a work
/// OneDrive folder "OneDrive - Company" becomes "OneDrive (work)".
/// </summary>
public static class PathPrivacy
{
    public const string OtherUser = "(user)";
    public const string WorkOneDrive = "OneDrive (work)";

    /// <summary>"wedding.mp4" → "(.mp4 file)": what kind of file it is, not what it is called (D-022).</summary>
    public static string HiddenName(TextSet t, string fileName) =>
        Path.GetExtension(fileName) is { Length: > 1 } ext ? t.HiddenFileName(ext.ToLowerInvariant()) : t.HiddenFileNameNoType;

    /// <summary>The places whose entries are folders, not files.</summary>
    public static bool ListsFolders(Cleanup.CleanupLocation place) => place.Scanner is Cleanup.CleanupCatalog.Leftovers or Actions.AdminCatalog.ProgramLeftovers;

    /// <summary>
    /// A path as a report shows it. With "Hide file and folder names" (REP-03, D-080) the user's own folder names and a
    /// server's name go too, not only the file's name, by the rules of the diagnostic copy
    /// (<see cref="Diagnostics.DiagnosticMask.MaskPath"/>): Windows' and programs' folders stay readable.
    /// </summary>
    public static string Shown(TextSet t, string path, string? userProfile, bool hideNames, bool folder = false) =>
        hideNames ? Diagnostics.DiagnosticMask.MaskPath(t, path, userProfile, folder) : Mask(path, userProfile);

    public static string Mask(string path, string? userProfile)
    {
        if (string.IsNullOrEmpty(path)) return path;
        var masked = MaskProfile(path, userProfile);
        var parts = masked.Split('\\', '/');
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("OneDrive - ", StringComparison.OrdinalIgnoreCase)) parts[i] = WorkOneDrive;
            // C:\Users\<name>\… (another user, a short 8.3 name, a profile on another drive): hide the name.
            if (i == 2 && parts[0].Length == 2 && parts[0][1] == ':' && parts[1].Equals("Users", StringComparison.OrdinalIgnoreCase)
                && !parts[2].Equals("Public", StringComparison.OrdinalIgnoreCase) && parts[2].Length > 0)
                parts[i] = OtherUser;
        }
        // Put the pieces back with the separators the path had.
        var result = new System.Text.StringBuilder(masked.Length);
        var sep = 0;
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0) { sep = masked.IndexOfAny(['\\', '/'], sep); result.Append(masked[sep]); sep++; }
            result.Append(parts[i]);
        }
        return result.ToString();
    }

    private static string MaskProfile(string path, string? userProfile)
    {
        if (string.IsNullOrEmpty(userProfile)) return path;
        var profile = userProfile.TrimEnd('\\', '/');
        if (path.Equals(profile, StringComparison.OrdinalIgnoreCase)) return "%USERPROFILE%";
        if (path.Length > profile.Length && path.StartsWith(profile, StringComparison.OrdinalIgnoreCase) && path[profile.Length] is '\\' or '/')
            return "%USERPROFILE%" + path[profile.Length..];
        return path;
    }
}
