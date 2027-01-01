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

    /// <summary>
    /// The animation settings as Windows has them (all documented SystemParametersInfo values): animations inside apps,
    /// windows sliding when minimised and maximised (the one you see most), menus, drop-down lists, smooth scrolling in
    /// lists and fading tips. Windows' own Settings → Accessibility → Visual effects → "Animation effects" switches
    /// these together (inbox 39), and so does Cetox; Undo puts each one back as it was.
    /// </summary>
    public sealed record AnimationSet(bool InsideApps, bool MinMax, bool Menus, bool Lists, bool ListScrolling, bool Tips)
    {
        public bool AnyOn => InsideApps || MinMax || Menus || Lists || ListScrolling || Tips;

        public static AnimationSet All(bool on) => new(on, on, on, on, on, on);
    }

    public static AnimationSet? ReadAnimations()
    {
        bool Get(uint action)
        {
            var value = false;
            return SystemParametersInfo(action, 0, ref value, 0) ? value : throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
        try
        {
            var info = new AnimationInfo { Size = (uint)Marshal.SizeOf<AnimationInfo>() };
            if (!SystemParametersInfo(GetAnimation, info.Size, ref info, 0)) return null;
            return new AnimationSet(Get(GetClientAreaAnimation), info.MinAnimate != 0, Get(GetMenuAnimation), Get(GetComboBoxAnimation),
                Get(GetListBoxSmoothScrolling), Get(GetToolTipAnimation));
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
    }

    public static SwitchState Animations()
    {
        var set = ReadAnimations();
        return new SwitchState(SwitchId.Animations, set?.AnyOn, Locked: false, CanChange: set is not null);
    }

    /// <summary>Null when changed; otherwise why not ("log" when the log line could not be written).</summary>
    public static string? SetAnimations(bool on, IActionLog log, DateTimeOffset now) => SetAnimations(AnimationSet.All(on), log, now);

    /// <summary>Sets every animation value as given (Undo passes the values read before the change).</summary>
    public static string? SetAnimations(AnimationSet set, IActionLog log, DateTimeOffset now)
    {
        var before = ReadAnimations();
        if (!log.Append(ActionLogFormat.Note(set.AnyOn ? "setting-on" : "setting-off", Batch(now), now, ["Animations"]))) return "log";
        var error = Apply(set);
        // Never half changed (review 0.10, 9): if one value failed, every value goes back as it was.
        if (error is not null && before is not null) Apply(before);
        return error;
    }

    /// <summary>Sets the six values; the reason of the first that failed, or null.</summary>
    private static string? Apply(AnimationSet set)
    {
        string? first = null;
        void Check(bool ok)
        {
            if (!ok) first ??= new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
        }
        var info = new AnimationInfo { Size = (uint)Marshal.SizeOf<AnimationInfo>(), MinAnimate = set.MinMax ? 1 : 0 };
        Check(SystemParametersInfo(SetClientAreaAnimation, 0, set.InsideApps ? 1 : 0, UpdateIniFile | SendChange));
        Check(SystemParametersInfo(SetAnimation, info.Size, ref info, UpdateIniFile | SendChange));
        Check(SystemParametersInfo(SetMenuAnimation, 0, set.Menus ? 1 : 0, UpdateIniFile | SendChange));
        Check(SystemParametersInfo(SetComboBoxAnimation, 0, set.Lists ? 1 : 0, UpdateIniFile | SendChange));
        Check(SystemParametersInfo(SetListBoxSmoothScrolling, 0, set.ListScrolling ? 1 : 0, UpdateIniFile | SendChange));
        Check(SystemParametersInfo(SetToolTipAnimation, 0, set.Tips ? 1 : 0, UpdateIniFile | SendChange));
        return first;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AnimationInfo
    {
        public uint Size;
        public int MinAnimate;
    }

    private const uint GetAnimation = 0x0048, SetAnimation = 0x0049, GetMenuAnimation = 0x1002, SetMenuAnimation = 0x1003,
        GetComboBoxAnimation = 0x1004, SetComboBoxAnimation = 0x1005, GetListBoxSmoothScrolling = 0x1006, SetListBoxSmoothScrolling = 0x1007,
        GetToolTipAnimation = 0x1016, SetToolTipAnimation = 0x1017;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, ref AnimationInfo value, uint winIni);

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

    /// <summary>Whether this user has a value of its own for tips; without one Windows uses its standard (on).</summary>
    public static bool TipsSet(RegistryKey? currentUser = null)
    {
        using var key = (currentUser ?? Registry.CurrentUser).OpenSubKey(TipsKey);
        return key?.GetValue(TipsValue) is not null;
    }

    /// <param name="removeValue">Undo where there was no value before: it is taken away again (WIN-01).</param>
    public static string? SetTips(bool on, IActionLog log, DateTimeOffset now, RegistryKey? currentUser = null, RegistryKey? machine = null, bool removeValue = false)
    {
        currentUser ??= Registry.CurrentUser;
        if (Tips(currentUser, machine).Locked) return "locked";
        if (!log.Append(ActionLogFormat.Note(on ? "setting-on" : "setting-off", Batch(now), now, ["Tips"]))) return "log";
        try
        {
            using var key = currentUser.CreateSubKey(TipsKey, writable: true);
            if (removeValue) key.DeleteValue(TipsValue, throwOnMissingValue: false);
            else key.SetValue(TipsValue, on ? 1 : 0, RegistryValueKind.DWord);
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
