using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json.Nodes;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Space;
using Cetox.Core.Startup;
using Cetox.Core.Watch;
using Microsoft.Win32;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>What the second blind test found, on a real Windows disk: leftovers that hold own data, what grew since a saved
/// scan, and names Windows cannot handle. Written from the requirements, before the code (D-079).</summary>
public sealed class SecondBlindTestDiskTests : IDisposable
{
    private const long Mb = 1L << 20;
    private static readonly DateTime Old = DateTime.UtcNow.AddDays(-400);
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-second-").FullName;

    public void Dispose() => Directory.Delete(@"\\?\" + _root, recursive: true);

    private static void Make(string path, long bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var f = new FileStream(path, FileMode.Create);
        f.SetLength(bytes);
    }

    /// <summary>Everything in the folder and the folder itself: made and last changed long ago.</summary>
    private static void Age(string folder)
    {
        foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetCreationTimeUtc(f, Old);
            File.SetLastWriteTimeUtc(f, Old);
        }
        foreach (var d in Directory.EnumerateDirectories(folder, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length).Append(folder))
        {
            Directory.SetCreationTimeUtc(d, Old);
            Directory.SetLastWriteTimeUtc(d, Old);
        }
    }

    private List<string> Offered() => CleanupMeasurer.Leftovers([_root], [], Mb, TimeSpan.FromDays(180), DateTimeOffset.Now)
        .Select(l => Path.GetFileName(l.Path)).ToList();

    /// <summary>One small file of the user deep in a big old cache keeps the whole folder out of the list.</summary>
    // Requirement: DUP-08
    [Theory]
    [InlineData(@"User Data\Default\Login Data")]
    [InlineData(@"logins.json")]
    [InlineData(@"backup\old\archive.mbox")]
    [InlineData(@"Profiles\x.default\Mail\Local Folders\Inbox")]
    [InlineData(@"savegame\save01.dat")]
    [InlineData(@"SaveGames\auto.save")]
    [InlineData(@"Spielstände\eins.bin")]
    [InlineData(@"a\b\c\d\e\EXAMPLE.KDBX")]
    public void DUP_08_a_folder_with_own_data_is_not_offered_and_one_without_is(string own)
    {
        foreach (var name in new[] { "QzvOwn", "QzvPlain" }) Make(Path.Join(_root, name, "Cache", "data_0"), 2 * Mb);
        Make(Path.Join(_root, "QzvOwn", own), 40);
        foreach (var d in Directory.GetDirectories(_root)) Age(d);
        Assert.Equal(["QzvPlain"], Offered());
    }

    // Requirement: DUP-08
    [Fact]
    public void DUP_08_own_data_in_a_hidden_file_counts_too()
    {
        Make(Path.Join(_root, "QzvOwn", "data_0"), 2 * Mb);
        var hidden = Path.Join(_root, "QzvOwn", "profile", "logins.json");
        Make(hidden, 40);
        File.SetAttributes(hidden, FileAttributes.Hidden | FileAttributes.System);
        Age(Path.Join(_root, "QzvOwn"));
        Assert.Empty(Offered());
    }

    // Requirement: DUP-08
    [Fact]
    public void DUP_08_an_ordinary_old_program_folder_is_offered()
    {
        foreach (var file in new[] { "cache.bin", "settings.ini", "app.dll", "data_0", @"logs\install.log", @"temp\a1.tmp" })
            Make(Path.Join(_root, "QzvPlain", file), Mb);
        Age(Path.Join(_root, "QzvPlain"));
        Assert.Equal(["QzvPlain"], Offered());
    }

    /// <summary>The same rule in the real Program Files, where only an administrator can make a folder.</summary>
    // Requirement: DUP-08
    [Fact]
    public void DUP_08_in_Program_Files_own_data_is_not_offered_and_an_ordinary_folder_is()
    {
        using (var me = WindowsIdentity.GetCurrent())
            if (!new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator))
            {
                Assert.NotEqual("true", Environment.GetEnvironmentVariable("CI"));
                return; // a developer's PC without administrator rights
            }
        // "app\data.ini" gives the ordinary folder the same shape: only the names differ.
        string[] files = [@"app\data.ini", @"User Data\Default\Login Data", @"profile\logins.json", @"Mail\Local Folders\Inbox", @"savegame\save01.dat"];
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var folders = files.Select(_ => Path.Join(programs, "QzvGoneTool" + Guid.NewGuid().ToString("N")[..8])).ToList();
        try
        {
            foreach (var (folder, file) in folders.Zip(files))
            {
                Directory.CreateDirectory(folder);
                OnlyAdministrators(folder);
                Make(Path.Join(folder, "data.bin"), AdminCatalog.ProgramLeftoverMin + 1);
                Make(Path.Join(folder, file), 40);
                foreach (var d in Directory.EnumerateDirectories(folder, "*", SearchOption.AllDirectories)) Owned(new DirectoryInfo(d));
                foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)) Owned(new FileInfo(f));
                Age(folder);
            }
            var found = ProgramLeftovers.Find(DateTimeOffset.Now).Select(l => l.Folder).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.Equal([files[0]], folders.Zip(files).Where(p => found.Contains(p.First)).Select(p => p.Second));
        }
        finally
        {
            foreach (var folder in folders)
                try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static readonly SecurityIdentifier Administrators = new("S-1-5-32-544");

    /// <summary>As an installer leaves it: owned by Administrators, no rights for this account itself, nor for whoever makes
    /// something in it. A folder this account could change is never offered (review 0.9, 2).</summary>
    private static void OnlyAdministrators(string folder)
    {
        var dir = new DirectoryInfo(folder);
        var acl = dir.GetAccessControl();
        acl.SetOwner(Administrators);
        acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: true);
        dir.SetAccessControl(acl);
        acl = dir.GetAccessControl();
        using (var me = WindowsIdentity.GetCurrent()) acl.PurgeAccessRules(me.User!);
        acl.PurgeAccessRules(new SecurityIdentifier(WellKnownSidType.CreatorOwnerSid, null));
        dir.SetAccessControl(acl);
    }

    private static void Owned(DirectoryInfo dir)
    {
        var acl = dir.GetAccessControl();
        acl.SetOwner(Administrators);
        dir.SetAccessControl(acl);
    }

    private static void Owned(FileInfo file)
    {
        var acl = file.GetAccessControl();
        acl.SetOwner(Administrators);
        file.SetAccessControl(acl);
    }

    /// <summary>Cetox is closed between two scans: the saved history gives the same true numbers.</summary>
    // Requirement: SPC-03
    [Fact]
    public void SPC_03_the_numbers_stay_true_through_the_saved_history()
    {
        var grew = GrewThroughTheFile(_ => { });
        foreach (var (name, growth) in new[] { ("Grown", 100 * Mb), ("New", 300 * Mb) })
        {
            var g = Assert.Single(grew, g => g.Path == name);
            if (g.AtLeast) Assert.InRange(g.Delta, growth - Mb, growth);
            else Assert.Equal(growth, g.Delta);
        }
    }

    /// <summary>The first scan after the update meets a file of 0.17.0, which left out folders under 50 MB without saying so.</summary>
    // Requirement: SPC-03
    [Fact]
    public void SPC_03_a_history_saved_by_an_older_version_never_gives_a_wrong_exact_number()
    {
        var grew = GrewThroughTheFile(json =>
        {
            foreach (var scan in json["Scans"]!.AsArray().Select(s => s!.AsObject()))
            {
                foreach (var extra in scan.Select(p => p.Key).Except(["Root", "Time", "Folders"]).ToList()) scan.Remove(extra);
                var folders = scan["Folders"]!.AsObject();
                foreach (var small in folders.Where(f => (long)f.Value! < 50 * Mb).Select(f => f.Key).ToList()) folders.Remove(small);
            }
        });
        var g = Assert.Single(grew, g => g.Path == "New");
        Assert.True(g.AtLeast);
        Assert.InRange(g.Delta, 249 * Mb, 250 * Mb);
        Assert.All(grew.Where(g => g.Path == "Grown"), g => Assert.True(g.AtLeast && g.Delta <= 80 * Mb));
    }

    private IReadOnlyList<Growth> GrewThroughTheFile(Action<JsonNode> change)
    {
        string scanned = Path.Join(_root, "scanned"), kept = Path.Join(_root, "kept");
        Directory.CreateDirectory(kept);
        Make(Path.Join(scanned, "Same", "a.bin"), 60 * Mb);
        Make(Path.Join(scanned, "Grown", "a.bin"), 30 * Mb);
        var store = new HistoryStore(kept);
        var h = new SpaceHistory();
        h.Record(SpaceScanner.Scan(scanned));
        Assert.True(store.Save(h));
        var json = JsonNode.Parse(File.ReadAllText(store.FilePath))!;
        change(json);
        File.WriteAllText(store.FilePath, json.ToJsonString());
        Make(Path.Join(scanned, "Grown", "a.bin"), 130 * Mb);
        Make(Path.Join(scanned, "New", "a.bin"), 300 * Mb);
        h = store.Load();
        h.Record(SpaceScanner.Scan(scanned));
        var pair = h.LastTwo(scanned);
        Assert.NotNull(pair);
        return [.. SpaceHistory.Grew(pair!.Value.Before, pair.Value.After)];
    }

    /// <summary>Windows cuts the dot or the space and reads the real folder beside it a second time, or finds nothing.</summary>
    // Requirement: ACT-08
    [Theory]
    [InlineData("foo.")]
    [InlineData("foo ")]
    public void ACT_08_Space_names_odd_folders_apart_from_really_unreadable_ones(string odd)
    {
        Make(Path.Join(_root, "foo", "real.bin"), 2000);
        Directory.CreateDirectory(@"\\?\" + Path.Combine(_root, odd));
        Directory.CreateDirectory(@"\\?\" + Path.Combine(_root, "alone" + odd[^1]));
        var locked = Path.Join(_root, "locked");
        Directory.CreateDirectory(locked);
        SpaceScanResult r;
        using (new Cetox.Tests.LockedFolder(locked)) r = SpaceScanner.Scan(_root);
        Assert.Equal((2, 1), (r.OddNames, r.UnreadableFolders));
        Assert.Equal(2000, r.Root.Size);
        Assert.Single(r.BiggestFiles);
    }
}

/// <summary>APP-01: a startup entry that is gone meanwhile, on a throw-away part of this user's registry.</summary>
public sealed class SecondBlindTestStartupTests : IDisposable
{
    private const string Run32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private static readonly DateTimeOffset Now = new(2027, 1, 2, 12, 0, 0, TimeSpan.Zero);
    private readonly string _hivePath = @"Software\CetoxTests\" + Guid.NewGuid().ToString("N");
    private readonly RegistryKey _hive;
    private readonly RegistryKey _machine; // stands in for HKLM
    private readonly string _folder = Directory.CreateTempSubdirectory("cetox-gone-").FullName;
    private readonly ActionLogFile _log;

    public SecondBlindTestStartupTests()
    {
        _hive = Registry.CurrentUser.CreateSubKey(_hivePath, writable: true);
        _machine = _hive.CreateSubKey("machine", writable: true);
        _log = new ActionLogFile(Path.Join(_folder, "actions.log"));
    }

    public void Dispose()
    {
        _machine.Dispose();
        _hive.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_hivePath, throwOnMissingSubKey: false);
        Directory.Delete(_folder, recursive: true);
    }

    private static StartupItem Item(string key, StartupSource source = StartupSource.RegistryRun, StartupScope scope = StartupScope.ThisUser, string? command = null) =>
        new(key, command ?? @"C:\Tools\" + key + ".exe", command ?? @"C:\Tools\" + key + ".exe", scope, source, Enabled: true, null, null, false, Key: key);

    private static void Put(RegistryKey hive, string run, string key)
    {
        using var k = hive.CreateSubKey(run, writable: true);
        k.SetValue(key, @"C:\Tools\" + key + ".exe");
    }

    private static byte[]? Value(RegistryKey hive, string path, string key)
    {
        using var k = hive.OpenSubKey(path);
        return k?.GetValue(key) as byte[];
    }

    private IReadOnlyList<(bool Done, string? Why)> Apply(bool on, params StartupItem[] items) =>
        [.. StartupSwitch.Apply(items, on, _log, Now, _hive, localMachine: _machine).Select(r => (r.Done, (string?)r.Why))];

    // Requirement: APP-01
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APP_01_a_Run_entry_that_is_gone_is_named_and_the_one_still_there_is_switched(bool on)
    {
        Put(_hive, StartupProbe.RunKey, "CetoxStays");
        var results = Apply(on, Item("CetoxGone"), Item("CetoxStays"));
        Assert.Equal((false, "gone"), results[0]);
        Assert.True(results[1].Done, results[1].Why);
        Assert.Null(Value(_hive, StartupProbe.ApprovedRun, "CetoxGone"));
        Assert.Equal(on, StartupCommand.IsEnabled(Value(_hive, StartupProbe.ApprovedRun, "CetoxStays")));
    }

    /// <summary>An uninstaller often leaves the old switch behind: it stays as it was.</summary>
    // Requirement: APP-01
    [Fact]
    public void APP_01_the_old_switch_of_an_entry_that_is_gone_is_not_written()
    {
        byte[] off = [0x03, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8];
        using (var k = _hive.CreateSubKey(StartupProbe.ApprovedRun)) k.SetValue("CetoxGone", off, RegistryValueKind.Binary);
        Assert.Equal((false, "gone"), Apply(on: true, Item("CetoxGone")).Single());
        Assert.Equal(off, Value(_hive, StartupProbe.ApprovedRun, "CetoxGone"));
    }

    // Requirement: APP-01
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APP_01_a_file_gone_from_the_Startup_folder_is_named_and_one_still_there_is_switched(bool on)
    {
        var there = Path.Join(_folder, "CetoxStays.lnk");
        File.WriteAllText(there, "x");
        var results = Apply(on, Item("CetoxGone.lnk", StartupSource.StartupFolder, command: Path.Join(_folder, "CetoxGone.lnk")),
            Item("CetoxStays.lnk", StartupSource.StartupFolder, command: there));
        Assert.Equal((false, "gone"), results[0]);
        Assert.True(results[1].Done, results[1].Why);
        Assert.Null(Value(_hive, StartupProbe.ApprovedFolder, "CetoxGone.lnk"));
        Assert.Equal(on, StartupCommand.IsEnabled(Value(_hive, StartupProbe.ApprovedFolder, "CetoxStays.lnk")));
    }

    // Requirement: APP-01
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APP_01_a_scheduled_task_that_is_gone_is_named(bool on) =>
        Assert.Equal((false, "gone"), Apply(on, Item(@"\CetoxTests-" + Guid.NewGuid().ToString("N"), StartupSource.ScheduledTask)).Single());

    /// <summary>The same name elsewhere (this user's part, the other bitness) is another entry.</summary>
    // Requirement: APP-01
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APP_01_an_entry_for_everyone_is_looked_for_in_its_own_place(bool wow32)
    {
        string own = wow32 ? Run32 : StartupProbe.RunKey, other = wow32 ? StartupProbe.RunKey : Run32;
        var approved = wow32 ? StartupProbe.ApprovedRun32 : StartupProbe.ApprovedRun;
        Put(_hive, StartupProbe.RunKey, "CetoxGone");
        Put(_machine, other, "CetoxGone");
        Put(_machine, own, "CetoxStays");
        var results = Apply(on: false, Item("CetoxGone", scope: StartupScope.AllUsers) with { Wow32 = wow32 },
            Item("CetoxStays", scope: StartupScope.AllUsers) with { Wow32 = wow32 });
        Assert.Equal((false, "gone"), results[0]);
        Assert.True(results[1].Done, results[1].Why);
        foreach (var path in new[] { StartupProbe.ApprovedRun, StartupProbe.ApprovedRun32 })
        {
            Assert.Null(Value(_machine, path, "CetoxGone"));
            Assert.Null(Value(_hive, path, "CetoxGone"));
        }
        Assert.False(StartupCommand.IsEnabled(Value(_machine, approved, "CetoxStays")));
    }
}
