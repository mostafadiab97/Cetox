namespace Cetox.Core.Startup;

/// <summary>Startup entries of Store apps (APP-03): Windows keeps a number per entry, with the meaning of the documented
/// StartupTaskState: 0 off, 1 turned off by the user, 2 on, 3 turned off by the organisation, 4 turned on by the organisation.</summary>
public static class StoreStartup
{
    /// <summary>On, off, or null when the number is missing or unknown.</summary>
    public static bool? IsOn(int? state) => state switch { 2 or 4 => true, 0 or 1 or 3 => false, _ => null };

    /// <summary>The app's own name; without one, the package name without the part after the last "_".</summary>
    public static string Name(string? displayName, string packageFamily)
    {
        var name = displayName?.Trim();
        if (!string.IsNullOrEmpty(name) && !name.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase) && !name.StartsWith("@{", StringComparison.Ordinal)) return name;
        var end = packageFamily.LastIndexOf('_');
        return end > 0 ? packageFamily[..end] : packageFamily;
    }
}
