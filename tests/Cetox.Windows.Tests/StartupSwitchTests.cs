using Cetox.Core.Actions;
using Cetox.Core.Startup;
using Microsoft.Win32;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Startup apps off and on (FR-14), on a throw-away part of this user's registry.</summary>
public sealed class StartupSwitchTests : IDisposable
{
    private readonly string _hivePath = @"Software\CetoxTests\" + Guid.NewGuid().ToString("N");
    private readonly RegistryKey _hive;
    private readonly string _logFile = Path.Join(Path.GetTempPath(), "cetox-startup-" + Guid.NewGuid().ToString("N")[..8] + ".log");
    private readonly ActionLogFile _log;
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    public StartupSwitchTests()
    {
        _hive = Registry.CurrentUser.CreateSubKey(_hivePath, writable: true);
        _log = new ActionLogFile(_logFile);
    }

    public void Dispose()
    {
        _hive.Dispose();
        try { Registry.CurrentUser.DeleteSubKeyTree(_hivePath, throwOnMissingSubKey: false); } catch (UnauthorizedAccessException) { }
        try { File.Delete(_logFile); } catch (IOException) { }
    }

    private static StartupItem Item(string key, StartupSource source = StartupSource.RegistryRun, StartupScope scope = StartupScope.ThisUser) =>
        new(key, @"C:\Tools\" + key + ".exe", @"C:\Tools\" + key + ".exe", scope, source, Enabled: true, null, null, false, Key: key);

    /// <summary>The entry itself, as Windows has it: only one that is there can be switched (APP-01).</summary>
    private static void Make(RegistryKey hive, string key, string path = StartupProbe.RunKey)
    {
        using var run = hive.CreateSubKey(path);
        run.SetValue(key, @"C:\Tools\" + key + ".exe");
    }

    private byte[]? Value(string path, string key) => _hive.OpenSubKey(path)?.GetValue(key) as byte[];

    [Fact]
    public void A_Run_entry_and_a_Startup_folder_file_are_turned_off_and_on_with_Windows_own_switch()
    {
        var run = Item("CetoxTestRun");
        Make(_hive, "CetoxTestRun");
        var folder = Item("CetoxTestFolder.lnk", StartupSource.StartupFolder) with { Command = _logFile }; // any file that is there
        File.WriteAllText(_logFile, "");
        var off = StartupSwitch.Apply([run, folder], on: false, _log, Now, _hive);
        Assert.All(off, r => Assert.True(r.Done, r.Why));
        Assert.False(StartupCommand.IsEnabled(Value(StartupProbe.ApprovedRun, "CetoxTestRun")));
        Assert.False(StartupCommand.IsEnabled(Value(StartupProbe.ApprovedFolder, "CetoxTestFolder.lnk")));
        var on = StartupSwitch.Apply([run, folder], on: true, _log, Now, _hive);
        Assert.All(on, r => Assert.True(r.Done, r.Why));
        Assert.True(StartupCommand.IsEnabled(Value(StartupProbe.ApprovedRun, "CetoxTestRun")));
        Assert.True(StartupCommand.IsEnabled(Value(StartupProbe.ApprovedFolder, "CetoxTestFolder.lnk")));
        var log = _log.ReadAll();
        Assert.Contains(log, l => l.Contains("\"startup-off\"", StringComparison.Ordinal) && l.Contains("CetoxTestRun (Run)", StringComparison.Ordinal));
        Assert.Contains(log, l => l.Contains("\"startup-on\"", StringComparison.Ordinal));
        Assert.DoesNotContain(log, l => l.Contains(@"C:\\Tools", StringComparison.Ordinal)); // names only, no paths
    }

    /// <summary>APP-03, NEV-10: a Store app has no switch other programs may use, and Windows' own tasks are never touched,
    /// whatever list the entry came from.</summary>
    [Fact]
    public void APP_03_Store_apps_and_tasks_of_Windows_itself_are_never_switched()
    {
        var store = Item("Made.Up_abc!Start", StartupSource.StoreApp);
        var windows = Item(@"\Microsoft\Windows\CetoxTest\NotThere", StartupSource.ScheduledTask);
        var results = StartupSwitch.Apply([store, windows], on: false, _log, Now, _hive);
        Assert.Equal(["windows-only", "unusual"], results.Select(r => r.Why));
        Assert.DoesNotContain(results, r => r.Done);
        Assert.Null(Value(StartupProbe.ApprovedRun, "Made.Up_abc!Start"));
    }

    /// <summary>APP-03, NEV-06: every source of this PC can be read, and nothing of Windows' own tasks is listed.</summary>
    [Fact]
    public void APP_03_every_source_is_read_and_tasks_of_Windows_itself_are_not_listed()
    {
        var read = StartupProbe.ReadAll();
        Assert.Empty(read.Unread);
        Assert.DoesNotContain(read.Items, i => i.Source == StartupSource.ScheduledTask && i.Key!.StartsWith(@"\Microsoft\Windows\", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Entries_for_everyone_change_only_in_the_machine_hive_given_by_the_helper()
    {
        using var machine = _hive.CreateSubKey("machine", writable: true); // stands in for HKLM
        var run64 = Item("ForAll", scope: StartupScope.AllUsers);
        var run32 = Item("ForAll32", scope: StartupScope.AllUsers) with { Wow32 = true };
        Make(machine, "ForAll");
        Make(machine, "ForAll32", StartupProbe.Run32Key);
        var results = StartupSwitch.Apply([run64, run32], on: false, _log, Now, _hive, localMachine: machine);
        Assert.All(results, r => Assert.True(r.Done, r.Why));
        Assert.False(StartupCommand.IsEnabled(machine.OpenSubKey(StartupProbe.ApprovedRun)?.GetValue("ForAll") as byte[]));
        Assert.False(StartupCommand.IsEnabled(machine.OpenSubKey(StartupProbe.ApprovedRun32)?.GetValue("ForAll32") as byte[]));
        Assert.Null(Value(StartupProbe.ApprovedRun, "ForAll")); // never written to this user's part
    }

    [Fact]
    public void An_unusual_value_and_an_entry_for_everyone_are_left_alone_and_said()
    {
        using (var approved = _hive.CreateSubKey(StartupProbe.ApprovedRun)) approved.SetValue("Odd", new byte[] { 0x09, 1, 2, 3, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
        Make(_hive, "Odd");
        var results = StartupSwitch.Apply([Item("Odd"), Item("ForAll", scope: StartupScope.AllUsers)], on: false, _log, Now, _hive);
        Assert.Equal((false, "unusual"), (results[0].Done, results[0].Why));
        Assert.Equal((false, "admin"), (results[1].Done, results[1].Why));
        Assert.Equal(new byte[] { 0x09, 1, 2, 3, 0, 0, 0, 0, 0, 0, 0, 0 }, Value(StartupProbe.ApprovedRun, "Odd"));
        Assert.Null(Value(StartupProbe.ApprovedRun, "ForAll"));
    }

    [Fact]
    public void Without_its_log_line_nothing_changes()
    {
        var blocker = Path.Join(Path.GetTempPath(), "cetox-not-a-folder-" + Guid.NewGuid().ToString("N")[..8]);
        File.WriteAllText(blocker, "");
        try
        {
            var results = StartupSwitch.Apply([Item("CetoxTestNoLog")], on: false, new ActionLogFile(Path.Join(blocker, "actions.log")), Now, _hive);
            Assert.Equal((false, "log"), (results[0].Done, results[0].Why));
            Assert.Null(Value(StartupProbe.ApprovedRun, "CetoxTestNoLog"));
        }
        finally { File.Delete(blocker); }
    }
}
