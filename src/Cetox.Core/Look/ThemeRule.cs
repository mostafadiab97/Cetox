namespace Cetox.Core.Look;

/// <summary>The user's colour-mode choice in the menu (P-001): follow Windows (pre-selected), or always light or dark.</summary>
public enum ThemeChoice
{
    System,
    Light,
    Dark,
}

/// <summary>
/// Which colour file Cetox uses. Order: Windows high contrast always wins (the user's own colours, accessibility);
/// then "--theme light|dark|contrast" (tests and screenshots; "contrast" draws the
/// high-contrast file with the PC's normal system colours, review U-07); then the choice in the menu; with "System", Windows' app mode.
/// Re-applied whenever one of these changes, so the window repaints without a restart.
/// </summary>
public static class ThemeRule
{
    public const string Light = "Light", Dark = "Dark", HighContrast = "HighContrast";

    public static string Mode(bool highContrast, string? forced, ThemeChoice choice, bool windowsAppsDark) =>
        highContrast || forced is "contrast" ? HighContrast
        : forced is "dark" ? Dark
        : forced is "light" ? Light
        : choice switch
        {
            ThemeChoice.Light => Light,
            ThemeChoice.Dark => Dark,
            _ => windowsAppsDark ? Dark : Light,
        };

    /// <summary>The value kept in settings.json; anything unknown (or nothing) means "System".</summary>
    public static ThemeChoice Parse(string? stored) => stored?.Trim().ToLowerInvariant() switch
    {
        "light" => ThemeChoice.Light,
        "dark" => ThemeChoice.Dark,
        _ => ThemeChoice.System,
    };

    public static string Store(ThemeChoice choice) => choice switch
    {
        ThemeChoice.Light => "light",
        ThemeChoice.Dark => "dark",
        _ => "system",
    };
}
