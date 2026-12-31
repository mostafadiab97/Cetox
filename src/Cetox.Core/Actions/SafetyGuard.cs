namespace Cetox.Core.Actions;

/// <summary>
/// The independent "never touch" check (0.5 plan, section 4). It does not trust the catalog: even if a place were
/// wrong, a file is refused unless it lies strictly inside its place's folder, that folder is deep enough to be a
/// cache (never a drive root, the profile, AppData or LocalAppData themselves), and neither the file nor its folder is
/// in or above a protected folder (the user's documents, desktop, pictures, music, videos, downloads, OneDrive, the
/// Windows and program folders, the holding areas). Windows paths are handled as text here (backslash or slash,
/// case-insensitive, "." and ".." refused), so the guard behaves the same in every test and on every PC.
/// </summary>
public sealed class SafetyGuard
{
    private readonly List<string> _protectedTrees;
    private readonly List<string> _neverARoot;
    private readonly List<string> _personal;
    private readonly List<string> _cloud;

    /// <param name="protectedTrees">Folders whose contents are never touched (and that may never lie inside a place).</param>
    /// <param name="neverARoot">Folders that may hold places but must never be a place themselves (profile, AppData).</param>
    /// <param name="personal">The user's own folders (Documents, Pictures, …): never touched, except a file the user
    /// ticked one by one (<see cref="PlannedFile.UserChose"/>, FR-15).</param>
    /// <param name="cloud">Folders another cloud program keeps the same on other devices (review D-15): nothing in them is
    /// touched. Unlike a protected folder, one may lie inside Pictures or Documents (iCloud Photos does): what the user
    /// ticked beside it may still go.</param>
    public SafetyGuard(IEnumerable<string> protectedTrees, IEnumerable<string> neverARoot, IEnumerable<string>? personal = null, IEnumerable<string>? cloud = null)
    {
        _cloud = (cloud ?? []).Select(Normal).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _personal = (personal ?? []).Select(Normal).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _protectedTrees = protectedTrees.Select(Normal).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _neverARoot = neverARoot.Select(Normal).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public int ProtectedCount => _protectedTrees.Count;

    /// <summary>Null when the file may be acted on; otherwise the reason it is refused.</summary>
    public string? Refuse(PlannedFile file)
    {
        if (Normal(file.Path) is not { } path) return Reasons.NotPlainPath;
        if (Normal(file.Root) is not { } root) return Reasons.PlaceNotPlain;
        if (IsDriveRoot(root)) return Reasons.PlaceIsDrive;
        if (_neverARoot.Any(n => Same(root, n))) return Reasons.PlaceTooGeneral;
        if (!Inside(path, root)) return Reasons.OutsidePlace;
        foreach (var p in _protectedTrees)
        {
            if (Same(path, p) || Inside(path, p)) return Reasons.ProtectedFolder;
            if (Same(root, p) || Inside(p, root)) return Reasons.PlaceHoldsProtected;
        }
        foreach (var p in _cloud)
        {
            if (Same(path, p) || Inside(path, p)) return Reasons.ProtectedFolder;
            if (!file.UserChose && (Same(root, p) || Inside(p, root))) return Reasons.PlaceHoldsProtected;
        }
        if (!file.UserChose)
            foreach (var p in _personal)
            {
                if (Same(path, p) || Inside(path, p)) return Reasons.PersonalFolder;
                if (Same(root, p) || Inside(p, root)) return Reasons.PlaceHoldsPersonal;
            }
        return null;
    }

    /// <summary>For a folder of a copied folder, removed at the end only when empty (inbox 49): the file rules, and the
    /// folder may neither be nor hold one of the user's main folders, a protected folder or a folder that is too general.</summary>
    public string? RefuseFolder(PlannedFile folder)
    {
        if (Refuse(folder with { UserChose = true }) is { } why) return why;
        var path = Normal(folder.Path)!;
        foreach (var p in _personal.Concat(_protectedTrees).Concat(_neverARoot).Concat(_cloud))
            if (Same(path, p) || Inside(p, path)) return Reasons.MainFolder;
        return null;
    }

    /// <summary>A full Windows path as text: "X:\a\b" (no trailing slash), or null when it is relative, has "." or ".."
    /// parts, empty parts, a device or UNC prefix, or characters Windows forbids in names.</summary>
    public static string? Normal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var p = raw.Replace('/', '\\');
        if (p.StartsWith(@"\\?\", StringComparison.Ordinal)) p = p[4..]; // long-path prefix of a local path
        if (p.Length < 3 || !char.IsAsciiLetter(p[0]) || p[1] != ':' || p[2] != '\\') return null; // UNC, relative, device
        var parts = p[3..].Split('\\');
        if (parts.Length == 1 && parts[0].Length == 0) return char.ToUpperInvariant(p[0]) + @":\";
        if (p.EndsWith('\\')) parts = parts[..^1];
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            // A folder written as an old 8.3 short name ("DOCUME~1") could hide a protected folder from a text check;
            // the planner always writes long names, so such a folder part is refused (the file name itself may be anything).
            if (i < parts.Length - 1 && ShortName.IsMatch(part)) return null;
            if (part.Length == 0 || part == "." || part == "..") return null;
            if (part.IndexOfAny(['<', '>', ':', '"', '|', '?', '*']) >= 0 || part.Any(char.IsControl)) return null;
            if (part.EndsWith(' ') || part.EndsWith('.')) return null; // Windows trims these: another file than it looks
        }
        return char.ToUpperInvariant(p[0]) + @":\" + string.Join('\\', parts);
    }

    private static readonly System.Text.RegularExpressions.Regex ShortName =
        new(@"^[^.~]{1,6}~[0-9]+(\.[^.]{0,3})?$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static bool IsDriveRoot(string p) => p.Length == 3;

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Strictly inside: "C:\a\b" is inside "C:\a", "C:\ab" is not.</summary>
    public static bool Inside(string path, string folder)
    {
        var f = folder.EndsWith('\\') ? folder : folder + "\\";
        return path.Length > f.Length && path.StartsWith(f, StringComparison.OrdinalIgnoreCase);
    }
}
