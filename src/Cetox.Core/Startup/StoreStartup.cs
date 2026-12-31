namespace Cetox.Core.Startup;

/// <summary>Startup entries of Store apps (APP-03): Windows keeps a number per entry, with the meaning of the documented
/// StartupTaskState: 0 off, 1 turned off by the user, 2 on, 3 turned off by the organisation, 4 turned on by the organisation.</summary>
public static class StoreStartup
{
    /// <summary>On, off, or null when the number is missing or unknown.</summary>
    public static bool? IsOn(int? state) => throw new NotImplementedException();

    /// <summary>The app's own name; without one, the package name without the part after the last "_".</summary>
    public static string Name(string? displayName, string packageFamily) => throw new NotImplementedException();
}
