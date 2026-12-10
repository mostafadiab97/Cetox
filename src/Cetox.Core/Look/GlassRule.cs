namespace Cetox.Core.Look;

/// <summary>
/// When the window shows the glass look (D-039): Mica behind a see-through title bar and sidebar. Everywhere else the
/// same colours are solid: Windows 10 and Windows 11 before 22H2 (no Mica), high contrast (the user's own colours),
/// transparency effects off, battery saver on, a remote desktop session (Mica is not drawn the same over it), or forced
/// solid (tests, <c>--solid</c>). Inactive windows are made solid by Windows itself. A backdrop Windows refuses is
/// handled in Glass.cs (the window stays solid).
/// </summary>
public static class GlassRule
{
    /// <summary>Windows 11 22H2: the first build with the documented system backdrop attribute.</summary>
    public const int FirstMicaBuild = 22621;

    public static bool Use(int windowsBuild, bool highContrast, bool transparencyEffects, bool batterySaver, bool forcedSolid,
        bool remoteSession = false) =>
        !forcedSolid && !highContrast && transparencyEffects && !batterySaver && !remoteSession && windowsBuild >= FirstMicaBuild;
}
