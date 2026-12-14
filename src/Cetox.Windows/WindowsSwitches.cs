using System.Runtime.InteropServices;
using Cetox.Core.Actions;
using Cetox.Core.Tweaks;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// The four Windows settings (FR-17, Q48 A). Each is read first; Cetox changes one only when the user clicks, writes the
/// log line first, and remembers the old value for Undo. A setting locked by the organization (a Policies value) is
/// never changed. Power mode and background permission per app have no documented way for other programs to change
/// them, so Cetox shows them and opens Windows' own page (L-01: documented ways only).
/// </summary>
public static class WindowsSwitches
{
    public const string TipsKey = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    public const string TipsValue = "SubscribedContent-338389Enabled"; // Settings → System → Notifications → "tips and suggestions"
    public const string TipsPolicyKey = @"Software\Policies\Microsoft\Windows\CloudContent";
    public const string BackgroundPolicyKey = @"Software\Policies\Microsoft\Windows\AppPrivacy";
    public const string PowerPage = "ms-settings:powersleep", AppsPage = "ms-settings:appsfeatures";

    public static SwitchState Animations()
    {
        var on = false;
        var ok = SystemParametersInfo(GetClientAreaAnimation, 0, ref on, 0);
        return new SwitchState(SwitchId.Animations, ok ? on : null, Locked: false, CanChange: ok);
    }

    /// <summary>Null when changed; otherwise why not ("log" when the log line could not be written).</summary>
    public static string? SetAnimations(bool on, IActionLog log, DateTimeOffset now)
    {
        if (!log.Append(ActionLogFormat.Note(on ? "setting-on" : "setting-off", Batch(now), now, ["Animations"]))) return "log";
        return SystemParametersInfo(SetClientAreaAnimation, 0, on ? 1 : 0, UpdateIniFile | SendChange)
            ? null : new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
    }

    /// <param name="currentUser">This user's hive (a test hive in tests).</param>
    /// <param name="machine">The machine hive for its Policies value (a test hive in tests).</param>
    public static SwitchState Tips(RegistryKey? currentUser = null, RegistryKey? machine = null)
    {
        currentUser ??= Registry.CurrentUser;
        machine ??= Registry.LocalMachine;
        var locked = Policy(currentUser, TipsPolicyKey, "DisableSoftLanding") || Policy(machine, TipsPolicyKey, "DisableSoftLanding");
        using var key = currentUser.OpenSubKey(TipsKey);
        var on = key?.GetValue(TipsValue) is not int v || v != 0; // no value: Windows shows tips
        return new SwitchState(SwitchId.Tips, on, locked, CanChange: !locked);
    }

    public static string? SetTips(bool on, IActionLog log, DateTimeOffset now, RegistryKey? currentUser = null, RegistryKey? machine = null)
    {
        currentUser ??= Registry.CurrentUser;
        if (Tips(currentUser, machine).Locked) return "locked";
        if (!log.Append(ActionLogFormat.Note(on ? "setting-on" : "setting-off", Batch(now), now, ["Tips"]))) return "log";
        try
        {
            using var key = currentUser.CreateSubKey(TipsKey, writable: true);
            key.SetValue(TipsValue, on ? 1 : 0, RegistryValueKind.DWord);
            return null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return ex.Message;
        }
    }

    /// <summary>The power mode Windows reports now (documented notification, which tells the current mode at once).</summary>
    public static SwitchState PowerMode()
    {
        int? mode = null;
        var got = new ManualResetEventSlim(); // not disposed: a late callback may still set it (review 0.9, 9)
        EffectivePowerModeCallback callback = (m, _) =>
        {
            try { mode ??= m; got.Set(); }
            catch (ObjectDisposedException) { } // never let an error escape on Windows' thread
        };
        try
        {
            if (PowerRegisterForEffectivePowerModeNotifications(EffectivePowerModeV2, callback, IntPtr.Zero, out var handle) == 0)
            {
                got.Wait(TimeSpan.FromSeconds(2));
                PowerUnregisterFromEffectivePowerModeNotifications(handle);
            }
        }
        catch (EntryPointNotFoundException) { } // older Windows
        GC.KeepAlive(callback);
        return new SwitchState(SwitchId.PowerMode, null, Locked: false, CanChange: false, Mode: mode?.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public static SwitchState BackgroundApps(RegistryKey? machine = null, RegistryKey? currentUser = null) =>
        new(SwitchId.BackgroundApps, null,
            Policy(machine ?? Registry.LocalMachine, BackgroundPolicyKey, "LetAppsRunInBackground") || Policy(currentUser ?? Registry.CurrentUser, BackgroundPolicyKey, "LetAppsRunInBackground"),
            CanChange: false);

    private static bool Policy(RegistryKey hive, string path, string value)
    {
        try
        {
            using var key = hive.OpenSubKey(path);
            return key?.GetValue(value) is not null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return false; }
    }

    private static string Batch(DateTimeOffset now) => "setting-" + now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);

    private const uint GetClientAreaAnimation = 0x1042, SetClientAreaAnimation = 0x1043, UpdateIniFile = 0x1, SendChange = 0x2;
    private const uint EffectivePowerModeV2 = 2;

    private delegate void EffectivePowerModeCallback(int mode, IntPtr context);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] ref bool value, uint winIni);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, nint value, uint winIni);

    [DllImport("powrprof.dll")]
    private static extern int PowerRegisterForEffectivePowerModeNotifications(uint version, EffectivePowerModeCallback callback, IntPtr context, out IntPtr handle);

    [DllImport("powrprof.dll")]
    private static extern int PowerUnregisterFromEffectivePowerModeNotifications(IntPtr handle);
}
