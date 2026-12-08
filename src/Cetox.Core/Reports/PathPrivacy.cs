namespace Cetox.Core.Reports;

/// <summary>
/// Reports are pasted into chats and tickets, so paths in them hide the user's own folder name:
/// C:\Users\someone\AppData → %USERPROFILE%\AppData (P-002).
/// </summary>
public static class PathPrivacy
{
    public static string Mask(string path, string? userProfile)
    {
        if (string.IsNullOrEmpty(userProfile) || string.IsNullOrEmpty(path)) return path;
        var profile = userProfile.TrimEnd('\\', '/');
        if (path.Equals(profile, StringComparison.OrdinalIgnoreCase)) return "%USERPROFILE%";
        if (path.Length > profile.Length && path.StartsWith(profile, StringComparison.OrdinalIgnoreCase) && path[profile.Length] is '\\' or '/')
            return "%USERPROFILE%" + path[profile.Length..];
        return path;
    }
}
