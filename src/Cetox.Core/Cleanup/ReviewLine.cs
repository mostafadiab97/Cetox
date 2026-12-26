namespace Cetox.Core.Cleanup;

/// <summary>
/// How one file reads in the review (review F-06, U-04): the file name first, then its folder, shortened so it fits,
/// relative to the place where possible ("Temp\sub"). What tells one file from the next is never cut off; the full
/// path stays in the tooltip, the spoken name and "Save list as text".
/// </summary>
public static class ReviewLine
{
    /// <summary>Folders longer than this are shortened in the middle.</summary>
    public const int FolderWidth = 48;

    /// <summary>Size and file name, shown in the normal ink.</summary>
    public static string Shown(string size, string path) => $"{size,10}   {Name(path)}";

    /// <summary>The folder after the name, shown in the muted colour.</summary>
    public static string Where(string path, string? root)
    {
        var name = Name(path);
        return Folder(path.Length > name.Length ? path[..^(name.Length + 1)] : "", root);
    }

    public static string Name(string path)
    {
        var i = path.LastIndexOf('\\');
        return i < 0 ? path : path[(i + 1)..];
    }

    /// <summary>The folder relative to the place's own folder (with its last name kept, "Temp\sub"), else the folder,
    /// shortened in the middle when long ("C:\Users\…\Cache\Data").</summary>
    public static string Folder(string folder, string? root)
    {
        var shown = folder;
        if (root is { Length: > 3 } r && (folder.Equals(r.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
            || folder.StartsWith(r.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)))
        {
            var top = r.TrimEnd('\\');
            shown = Name(top) + folder[top.Length..];
        }
        if (shown.Length <= FolderWidth) return shown;
        var parts = shown.Split('\\');
        if (parts.Length <= 3) return shown[..(FolderWidth / 2)] + "…" + shown[^(FolderWidth / 2 - 1)..];
        // Keep the start (drive and first folder) and as many of the last folders as fit.
        var head = parts[0] + "\\" + parts[1];
        var tail = parts[^1];
        for (var i = parts.Length - 2; i > 1 && head.Length + tail.Length + parts[i].Length + 3 <= FolderWidth; i--)
            tail = parts[i] + "\\" + tail;
        return head + "\\…\\" + tail;
    }
}
