using System.Text;

namespace Cetox.Core.Actions;

/// <summary>
/// What lies in a Recycle Bin (NEV-05). Windows keeps two files for each item in "X:\$Recycle.Bin\account number": "$I…" with
/// the original path, size and time, and "$R…" with the content. Read only, and only to answer whether a file that is gone from
/// its folder really arrived there.
/// </summary>
public static class BinContents
{
    /// <summary>The newest item that came from <paramref name="original"/>, or null.</summary>
    public static string? Find(string binFolder, string original)
    {
        string? newest = null;
        long when = long.MinValue;
        foreach (var info in Notes(binFolder))
        {
            if (Read(info) is not { } item || !string.Equals(item.Original, original, StringComparison.OrdinalIgnoreCase) || item.Deleted < when) continue;
            var content = Path.Join(binFolder, "$R" + Path.GetFileName(info)[2..]);
            if (File.Exists(content) || Directory.Exists(content)) (newest, when) = (content, item.Deleted);
        }
        return newest;
    }

    private static string[] Notes(string folder)
    {
        try { return Directory.Exists(folder) ? Directory.GetFiles(folder, "$I*") : []; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    private static (string Original, long Deleted)? Read(string info)
    {
        try
        {
            var b = File.ReadAllBytes(info);
            if (b.Length < 28) return null;
            // Version 2 (Windows 10 and later): the length of the path, then the path. Version 1: 260 characters.
            var path = BitConverter.ToInt64(b, 0) == 2 ? b.AsSpan(28) : b.AsSpan(24);
            var text = Encoding.Unicode.GetString(path[..(path.Length & ~1)]);
            var end = text.IndexOf('\0', StringComparison.Ordinal);
            return (end < 0 ? text : text[..end], BitConverter.ToInt64(b, 16));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
