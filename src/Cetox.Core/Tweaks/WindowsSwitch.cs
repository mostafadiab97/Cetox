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
    /// <summary>A plain name for the mode number, or null for one Cetox does not know.</summary>
    public static string? Name(TextSet t, int mode) => mode switch
    {
        0 or 1 => t.PowerSaver,
        2 or 3 => t.PowerBetterBattery,
        4 => t.PowerBalanced,
        5 or 6 => t.PowerBest,
        7 => t.PowerGame,
        8 => t.PowerMixedReality,
        _ => null,
    };
}
