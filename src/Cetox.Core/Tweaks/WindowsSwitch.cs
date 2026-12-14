namespace Cetox.Core.Tweaks;

/// <summary>The four Windows settings Cetox offers (FR-17, Q48 A).</summary>
public enum SwitchId { Animations, Tips, PowerMode, BackgroundApps }

/// <summary>
/// One Windows setting as it is now. <see cref="On"/> is null when Cetox cannot read it. <see cref="Locked"/>: set by the
/// organization (a value under the Policies keys): shown as such, with no switch. <see cref="CanChange"/>: Cetox changes
/// it itself; otherwise it opens Windows' own page (Windows offers no documented way for other programs, L-01).
/// <see cref="Mode"/>: for the power mode, the mode Windows reports.
/// </summary>
public sealed record SwitchState(SwitchId Id, bool? On, bool Locked, bool CanChange, string? Mode = null);

/// <summary>Windows' power modes as Windows reports them (EFFECTIVE_POWER_MODE, documented).</summary>
public static class PowerModes
{
    /// <summary>A plain name for the mode number, or null for one Cetox does not know. The numbers are those of the
    /// original declaration (0 battery saver … 6 mixed reality); the newer "energy saver" names are aliases of 0 and 1
    /// (review 0.9, 8).</summary>
    public static string? Name(TextSet t, int mode) => mode switch
    {
        0 => t.PowerSaver,
        1 => t.PowerBetterBattery,
        2 => t.PowerBalanced,
        3 or 4 => t.PowerBest,
        5 => t.PowerGame,
        6 => t.PowerMixedReality,
        _ => null,
    };
}
