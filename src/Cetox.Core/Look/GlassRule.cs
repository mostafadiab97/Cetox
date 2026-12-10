namespace Cetox.Core.Look;

/// <summary>
/// When the window shows the glass look (D-039; owner 2026-12-10: Cetox's own background under the glass, the same on
/// every PC, Windows 10 included). Cetox draws the glass inside its own window, so no Windows feature is needed.
/// Solid instead: high contrast (the user's own colours), transparency effects switched off in Windows (the user asked
/// for a flat look), or forced solid (tests, <c>--solid</c>).
/// </summary>
public static class GlassRule
{
    public static bool Use(bool highContrast, bool transparencyEffects, bool forcedSolid) =>
        !forcedSolid && !highContrast && transparencyEffects;
}
