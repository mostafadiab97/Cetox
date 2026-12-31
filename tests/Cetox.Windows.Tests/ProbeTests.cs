using Cetox.Core.Space;
using Xunit;

namespace Cetox.Windows.Tests;

public class ProbeTests
{
    [Fact]
    public void Reads_Windows_facts() => Assert.NotNull(WindowsProbe.ReadWindows().Build);

    [Fact]
    public void Reads_at_least_the_system_drive() =>
        Assert.Contains(WindowsProbe.ReadDrives(), d => d.TotalBytes > 0 && d.FreeBytes >= 0);

    [Fact]
    public void Startup_list_reads_without_failing() => Assert.NotNull(StartupProbe.Read());

    [Fact]
    public async Task Running_apps_are_measured()
    {
        var apps = await ProcessProbe.MeasureAsync(TimeSpan.FromMilliseconds(300));
        Assert.NotEmpty(apps);
        Assert.All(apps, a => Assert.InRange(a.CpuPercent, 0, 100));
    }

    [Fact]
    public void Scanning_a_system_folder_without_admin_goes_on()
    {
        var windir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var r = SpaceScanner.Scan(Path.Join(windir, "System32", "drivers"));
        Assert.True(r.Root.Size > 0);
    }
}

public sealed class SettingsTests : IDisposable
{
    /// <summary>Q65 A: a damaged window place never costs the user the other choices, and is replaced at the next closing.</summary>
    [Theory]
    [InlineData("12345")]
    [InlineData("{\"x\":[1]}")]
    [InlineData("\"nonsense\"")]
    [InlineData("null")]
    public void A_damaged_window_place_keeps_the_other_settings(string value)
    {
        var store = new SettingsStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.FilePath, "{\"HoldingDays\":14,\"WindowPlace\":" + value + "}");
        var s = store.Load();
        Assert.Equal(14, s.HoldingDays);
        Assert.Null(Cetox.Core.Watch.WindowPlace.Parse(s.LastWindowPlace));
        s.LastWindowPlace = "1 2 900 600 | 0 0 1920 1080 | 96 | normal";
        Assert.True(store.Save(s));
        Assert.NotNull(Cetox.Core.Watch.WindowPlace.Parse(new SettingsStore(_folder).Load().LastWindowPlace));
        Assert.Equal(14, store.Load().HoldingDays);
    }

    private readonly string _folder = Directory.CreateTempSubdirectory("cetox-settings-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Saves_and_loads_the_choice()
    {
        var store = new SettingsStore(_folder);
        Assert.Null(store.Load().CheckForUpdatesAtStart);
        Assert.True(store.Save(new AppSettings { CheckForUpdatesAtStart = true }));
        Assert.True(store.Load().CheckForUpdatesAtStart);
        Assert.False(File.Exists(store.FilePath + ".tmp"));
    }

    [Fact]
    public void Keeps_keys_it_does_not_know()
    {
        var store = new SettingsStore(_folder);
        File.WriteAllText(store.FilePath, "{\"CheckForUpdatesAtStart\": false, \"FutureOption\": 42}");
        var s = store.Load();
        s.CheckForUpdatesAtStart = true;
        Assert.True(store.Save(s));
        Assert.Contains("FutureOption", File.ReadAllText(store.FilePath));
    }

    [Fact]
    public void A_broken_file_is_set_aside_not_lost()
    {
        var store = new SettingsStore(_folder);
        File.WriteAllText(store.FilePath, "{ not json");
        Assert.Null(store.Load().CheckForUpdatesAtStart);
        Assert.Single(Directory.GetFiles(_folder, "settings.json.broken-*"));
    }

    [Fact]
    public async Task Windows_status_reads_without_admin_rights_and_never_throws()
    {
        var facts = await StatusProbe.ReadAllAsync();
        Assert.True(facts.Updates.Uptime > TimeSpan.Zero);
        var checks = Cetox.Core.Status.StatusPageModel.Build(Cetox.Core.Texts.English, facts, WindowsProbe.ReadWindows());
        Assert.NotEmpty(checks);
    }

    [Fact]
    public void History_survives_a_round_trip_and_a_broken_file_is_set_aside()
    {
        var store = new HistoryStore(_folder);
        var h = new Cetox.Core.Watch.SpaceHistory();
        h.Record([new Cetox.Core.DriveFacts("C:", 100, 40)], DateTimeOffset.Now);
        Assert.True(store.Save(h));
        Assert.Single(store.Load().Points);
        File.WriteAllText(store.FilePath, "{ not json");
        Assert.Empty(store.Load().Points);
        Assert.Single(Directory.GetFiles(_folder, "history.json.broken-*"));
    }

    [Fact]
    public void A_locked_history_file_is_never_replaced_by_an_empty_one()
    {
        var store = new HistoryStore(_folder);
        var h = new Cetox.Core.Watch.SpaceHistory();
        h.Record([new Cetox.Core.DriveFacts("C:", 100, 40)], DateTimeOffset.Now);
        Assert.True(store.Save(h));
        using (new FileStream(store.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Empty(store.Load().Points);
            Assert.True(store.ReadFailed);
            Assert.False(store.Save(new Cetox.Core.Watch.SpaceHistory()));
        }
        Assert.Single(store.Load().Points);
    }

    [Fact]
    public void A_junction_place_is_not_walked()
    {
        var target = Path.Join(_folder, "target");
        Directory.CreateDirectory(target);
        File.WriteAllBytes(Path.Join(target, "a.bin"), new byte[1000]);
        var link = Path.Join(_folder, "link");
        try { Directory.CreateSymbolicLink(link, target); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return; } // needs developer mode or admin
        Assert.Equal(0, Cetox.Core.Cleanup.CleanupMeasurer.Walk(link, null, null, CancellationToken.None).Bytes);
    }

    [Fact]
    public void The_sign_in_check_is_one_visible_startup_entry_that_unticking_removes()
    {
        var was = SignInCheck.Current(); // restored exactly afterwards: the test must not change the runner's own setting
        try
        {
            Assert.True(SignInCheck.Set(true, @"C:\Example\Cetox.exe"));
            Assert.True(SignInCheck.IsOn());
            Assert.Contains(StartupProbe.Read(), s => s.Name == SignInCheck.ValueName);
            Assert.True(SignInCheck.Set(false, @"C:\Example\Cetox.exe"));
            Assert.False(SignInCheck.IsOn());

            // Turned off in Task Manager: the entry is there, but Windows does not run it, so the check is off (second
            // review O R-16); ticking it again really turns it on.
            Assert.True(SignInCheck.Set(true, @"C:\Example\Cetox.exe"));
            using (var approved = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(StartupProbe.ApprovedRun))
                approved.SetValue(SignInCheck.ValueName, Cetox.Core.Startup.StartupApproval.Set(null, on: false, DateTime.UtcNow)!, Microsoft.Win32.RegistryValueKind.Binary);
            Assert.False(SignInCheck.IsOn());
            SignInCheck.Repair(@"C:\Example 2\Cetox.exe"); // the old one is gone: pointed here, still off
            Assert.Contains("Example 2", SignInCheck.Current(), StringComparison.Ordinal);
            Assert.False(SignInCheck.IsOn());
            Assert.True(SignInCheck.Set(true, @"C:\Example\Cetox.exe"));
            Assert.True(SignInCheck.IsOn());
        }
        finally
        {
            if (was is null) SignInCheck.Set(false, "");
            else Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")!.SetValue(SignInCheck.ValueName, was);
        }
    }

    [Theory]
    [InlineData("\"C:\\Apps\\Cetox.exe\" --watch", true, false)]  // another Cetox that is still there keeps the check
    [InlineData("\"C:\\Apps\\Cetox.exe\" --watch", false, true)]  // a moved copy: its old place is gone
    [InlineData("\"E:\\Tools\\cetox.EXE\" --watch", false, false)] // already this one
    [InlineData("", false, true)]                                  // damaged
    public void The_sign_in_check_moves_only_when_its_program_is_gone(string command, bool oldIsThere, bool repair) =>
        Assert.Equal(repair, SignInCheck.NeedsRepair(command, @"E:\Tools\Cetox.exe", _ => oldIsThere));

    /// <summary>Review X-06: the folder goes to Explorer itself, so a program of the same name beside it is never started.</summary>
    [Fact]
    public void A_folder_is_opened_by_Explorer_and_never_as_a_bare_path()
    {
        var folder = Directory.CreateDirectory(Path.Join(_folder, "Photos, 2024")).FullName;
        var command = FolderOpener.Command(folder)!;
        Assert.Equal(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), command.FileName);
        Assert.Equal("\"" + folder + "\"", command.Arguments);
        Assert.False(command.UseShellExecute);
        Assert.Equal("\"C:\\\"", FolderOpener.Command(@"C:\")!.Arguments);
        Assert.Null(FolderOpener.Command(Path.Join(_folder, "gone")));
        Assert.Null(FolderOpener.Command("Photos"));
    }

    [Fact]
    public void A_short_name_of_the_temporary_folder_is_recognised() // review X-10
    {
        var temp = Directory.CreateDirectory(Path.Join(_folder, "A long temporary folder")).FullName;
        var program = Path.Join(temp, "x.exe");
        File.WriteAllText(program, "");
        Assert.True(LongPaths.InTemp(program, temp));
        Assert.False(LongPaths.InTemp(program, Path.Join(_folder, "other")));
        var buffer = new char[1024];
        var length = GetShortPathNameW(temp, buffer, buffer.Length);
        if (length <= 0) return; // no short names on this drive
        Assert.True(LongPaths.InTemp(Path.Join(new string(buffer, 0, length), "x.exe"), temp));
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetShortPathNameW(string path, [System.Runtime.InteropServices.Out] char[] shortPath, int size);

    [Fact]
    public void A_locked_file_is_not_overwritten_with_empty_choices()
    {
        var store = new SettingsStore(_folder);
        Assert.True(store.Save(new AppSettings { CheckForUpdatesAtStart = true }));
        using (new FileStream(store.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Null(store.Load().CheckForUpdatesAtStart);
            Assert.True(store.ReadFailed);
            Assert.False(store.Save(new AppSettings { CheckForUpdatesAtStart = false }));
        }
        Assert.True(store.Load().CheckForUpdatesAtStart); // the saved choice survived
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
    }

    [Fact]
    public void The_program_file_of_this_process_is_found_with_limited_rights() =>
        Assert.EndsWith(".exe", FileFacts.ProcessImagePath(Environment.ProcessId), StringComparison.OrdinalIgnoreCase);

    [Fact]
    public async Task Self_test_passes_on_this_machine()
    {
        var results = await SelfTest.RunAsync(_folder);
        Assert.All(results, r => Assert.True(r.Passed, $"{r.Name}: {r.Detail}"));
        Assert.Empty(Directory.GetDirectories(_folder, "selftest-*")); // the test folder is removed again
    }
}
