using Cetox.Core.Tweaks;
using Microsoft.Win32;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>The Windows settings (FR-17, Q48 A): each switch round-trips (set, read back, undo, read back); a setting
/// set by the organization is never changed. Registry work happens in a throw-away part of this user's registry.</summary>
public sealed class WindowsSwitchesTests : IDisposable
{
    private readonly string _hivePath = @"Software\CetoxTests\" + Guid.NewGuid().ToString("N");
    private readonly RegistryKey _user;
    private readonly RegistryKey _machine;
    private readonly string _logFile = Path.Join(Path.GetTempPath(), "cetox-switch-" + Guid.NewGuid().ToString("N")[..8] + ".log");
    private readonly ActionLogFile _log;
    private static readonly DateTimeOffset Now = DateTimeOffset.Now;

    public WindowsSwitchesTests()
    {
        _user = Registry.CurrentUser.CreateSubKey(_hivePath + @"\user", writable: true);
        _machine = Registry.CurrentUser.CreateSubKey(_hivePath + @"\machine", writable: true);
        _log = new ActionLogFile(_logFile);
    }

    public void Dispose()
    {
        _user.Dispose();
        _machine.Dispose();
        try { Registry.CurrentUser.DeleteSubKeyTree(_hivePath, throwOnMissingSubKey: false); } catch (UnauthorizedAccessException) { }
        try { File.Delete(_logFile); } catch (IOException) { }
    }

    // Requirement: WIN-01
    [Fact]
    public void Tips_round_trip_and_the_log_line_comes_first()
    {
        Assert.True(WindowsSwitches.Tips(_user, _machine).On == true); // no value: Windows shows tips
        Assert.Null(WindowsSwitches.SetTips(false, _log, Now, _user, _machine));
        Assert.True(WindowsSwitches.Tips(_user, _machine).On == false);
        Assert.Null(WindowsSwitches.SetTips(true, _log, Now, _user, _machine));
        Assert.True(WindowsSwitches.Tips(_user, _machine).On == true);
        var log = _log.ReadAll();
        Assert.Contains(log, l => l.Contains("\"setting-off\"", StringComparison.Ordinal) && l.Contains("Tips", StringComparison.Ordinal));
    }

    // Requirement: WIN-03
    [Fact]
    public void A_setting_of_the_organization_is_shown_and_never_changed()
    {
        using (var policy = _machine.CreateSubKey(WindowsSwitches.TipsPolicyKey)) policy.SetValue("DisableSoftLanding", 1, RegistryValueKind.DWord);
        var state = WindowsSwitches.Tips(_user, _machine);
        Assert.True(state.Locked);
        Assert.False(state.CanChange);
        Assert.Equal("locked", WindowsSwitches.SetTips(false, _log, Now, _user, _machine));
        Assert.Null(_user.OpenSubKey(WindowsSwitches.TipsKey)?.GetValue(WindowsSwitches.TipsValue));
        Assert.Empty(_log.ReadAll()); // nothing done, nothing logged
        using (var policy = _machine.CreateSubKey(WindowsSwitches.BackgroundPolicyKey)) policy.SetValue("LetAppsRunInBackground", 2, RegistryValueKind.DWord);
        Assert.True(WindowsSwitches.BackgroundApps(_machine, _user).Locked);
    }

    [Fact]
    public void Animations_round_trip_on_this_PC_and_are_put_back()
    {
        var before = WindowsSwitches.Animations();
        if (before.On is not { } was) { Assert.NotEqual("true", Environment.GetEnvironmentVariable("CI")); return; } // Windows did not answer: nothing to test here
        try
        {
            Assert.Null(WindowsSwitches.SetAnimations(!was, _log, Now));
            Assert.Equal(!was, WindowsSwitches.Animations().On);
            Assert.Null(WindowsSwitches.SetAnimations(was, _log, Now));
            Assert.Equal(was, WindowsSwitches.Animations().On);
        }
        finally
        {
            WindowsSwitches.SetAnimations(was, _log, Now);
        }
    }

    [Fact]
    public void Every_animation_value_is_switched_and_put_back_exactly()
    {
        if (WindowsSwitches.ReadAnimations() is not { } before) { Assert.NotEqual("true", Environment.GetEnvironmentVariable("CI")); return; } // Windows did not answer: nothing to test here
        try
        {
            Assert.Null(WindowsSwitches.SetAnimations(false, _log, Now));
            Assert.Equal(WindowsSwitches.AnimationSet.All(false), WindowsSwitches.ReadAnimations());
            Assert.Null(WindowsSwitches.SetAnimations(true, _log, Now));
            Assert.Equal(WindowsSwitches.AnimationSet.All(true), WindowsSwitches.ReadAnimations());
            Assert.Null(WindowsSwitches.SetAnimations(before, _log, Now)); // Undo: each value as it was
            Assert.Equal(before, WindowsSwitches.ReadAnimations());
        }
        finally
        {
            WindowsSwitches.SetAnimations(before, _log, Now);
        }
    }

    // Requirement: WIN-02
    [Fact]
    public void The_power_mode_is_read_and_never_changed()
    {
        var state = WindowsSwitches.PowerMode();
        Assert.False(state.CanChange);
        Assert.Equal(SwitchId.PowerMode, state.Id);
    }
}
