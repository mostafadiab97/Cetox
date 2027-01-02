using System.Text.RegularExpressions;
using Cetox.Core.Startup;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>APP-03 and NEV-06: Store apps and scheduled tasks that start at sign-in are listed too, and what could not be
/// read is never shown as nothing. Written from the requirement, before the code (D-079).</summary>
public sealed class StartupSourcesRequirementTests
{
    private const string Me = "S-1-5-21-1-2-3-1001", SomeoneElse = "S-1-5-21-1-2-3-1002";
    private const string Everyone = "<LogonTrigger><Enabled>true</Enabled></LogonTrigger>";
    private const string Program = @"<Exec><Command>C:\Apps\Updater.exe</Command><Arguments>--quiet</Arguments></Exec>";

    private static readonly TextSet T = Texts.English;

    private static string For(string user) => $"<LogonTrigger><Enabled>true</Enabled><UserId>{user}</UserId></LogonTrigger>";

    /// <summary>A task as Windows writes it, with the parts that matter filled in.</summary>
    private static string Task(string triggers, string actions = Program, string settings = "", string principals = "") =>
        $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.4" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo><Author>Made Up Vendor</Author></RegistrationInfo>
          <Triggers>{triggers}</Triggers>
          <Principals>{principals}</Principals>
          <Settings>{settings}</Settings>
          <Actions Context="Author">{actions}</Actions>
        </Task>
        """;

    private static StartupItem? Read(string xml, bool enabled = true, string path = @"\Vendor\Updater") =>
        SignInTask.Read(path, xml, enabled, user => user == Me);

    // ---- Store apps ----

    /// <summary>APP-03: 2 and 4 are on; 0, 1 and 3 are off.</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void APP_03_the_number_of_a_store_app_says_on_or_off(int state, bool on) => Assert.Equal(on, StoreStartup.IsOn(state));

    /// <summary>NEV-06: a number that is missing or that nobody knows is neither on nor off.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void NEV_06_an_unknown_number_is_not_called_on_or_off(int? state) => Assert.Null(StoreStartup.IsOn(state));

    /// <summary>APP-03: the app's own name when it has one; otherwise the package name, never a resource address.</summary>
    [Theory]
    [InlineData("Made Up Player", "Made Up Player")]
    [InlineData("  Made Up Player ", "Made Up Player")]
    [InlineData(null, "MadeUp.Player")]
    [InlineData("", "MadeUp.Player")]
    [InlineData("   ", "MadeUp.Player")]
    [InlineData("ms-resource:AppName", "MadeUp.Player")]
    [InlineData("ms-resource://MadeUp.Player/Resources/AppName", "MadeUp.Player")]
    [InlineData("@{MadeUp.Player_1.0.0.0_x64__abc123?ms-resource://MadeUp.Player/Resources/AppName}", "MadeUp.Player")]
    public void APP_03_a_store_app_has_a_readable_name(string? displayName, string expected) =>
        Assert.Equal(expected, StoreStartup.Name(displayName, "MadeUp.Player_abc123"));

    /// <summary>APP-03: only the part after the last "_" is taken off the package name.</summary>
    [Theory]
    [InlineData("Made_Up.Player_abc123", "Made_Up.Player")]
    [InlineData("MadeUp.Player", "MadeUp.Player")]
    public void APP_03_only_the_last_part_of_the_package_name_goes(string package, string expected) =>
        Assert.Equal(expected, StoreStartup.Name(null, package));

    // ---- Scheduled tasks: Windows' own ----

    /// <summary>APP-03: the folder \Microsoft\Windows and everything below it is Windows' own, in any letter case.</summary>
    [Theory]
    [InlineData(@"\Microsoft\Windows\Cleanup")]
    [InlineData(@"\Microsoft\Windows\Some Part\Deeper\Task")]
    [InlineData(@"\microsoft\WINDOWS\Some Part\Task")]
    [InlineData(@"\Microsoft\Windows")]
    public void APP_03_windows_own_tasks_are_known(string path) => Assert.True(SignInTask.IsWindowsOwn(path));

    /// <summary>APP-03, NEV-06: a task that only looks like Windows' own is listed.</summary>
    [Theory]
    [InlineData(@"\Microsoft\Office\Updates")]
    [InlineData(@"\Microsoft\WindowsUpdateHelper")]
    [InlineData(@"\Microsoft\WindowsUpdateHelper\Task")]
    [InlineData(@"\Microsoft\Windows Extra\Task")]
    [InlineData(@"\Vendor\Microsoft\Windows\Task")]
    [InlineData(@"\Windows\Task")]
    [InlineData(@"\Vendor\Updater")]
    [InlineData(@"\Updater")]
    public void APP_03_other_tasks_are_not_taken_for_windows_own(string path) => Assert.False(SignInTask.IsWindowsOwn(path));

    // ---- Scheduled tasks: the entry ----

    /// <summary>APP-03: a task that starts a program at sign-in is an entry with its name, key, program and state.</summary>
    [Fact]
    public void APP_03_a_task_at_sign_in_is_an_entry()
    {
        var item = Read(Task(Everyone));
        Assert.NotNull(item);
        Assert.Equal("Updater", item.Name);
        Assert.Equal(@"\Vendor\Updater", item.Key);
        Assert.Equal(StartupSource.ScheduledTask, item.Source);
        Assert.Equal(StartupScope.AllUsers, item.Scope);
        Assert.Equal(@"C:\Apps\Updater.exe --quiet", item.Command);
        Assert.Equal(@"C:\Apps\Updater.exe", item.ExecutablePath);
        Assert.True(item.Enabled);
        Assert.True(item.StateKnown);
    }

    /// <summary>APP-03: the name is the last part of the path, at any depth.</summary>
    [Theory]
    [InlineData(@"\Updater", "Updater")]
    [InlineData(@"\Vendor\Product\Start at sign-in", "Start at sign-in")]
    public void APP_03_the_name_is_the_last_part_of_the_path(string path, string name)
    {
        var item = Read(Task(Everyone), path: path);
        Assert.NotNull(item);
        Assert.Equal(name, item.Name);
        Assert.Equal(path, item.Key);
    }

    /// <summary>APP-03: on or off is what Windows says about the task, not a word somewhere in its text.</summary>
    [Theory]
    [InlineData(true, "<Enabled>false</Enabled>")]
    [InlineData(false, "<Enabled>true</Enabled>")]
    [InlineData(false, "")]
    public void APP_03_on_or_off_is_what_windows_says(bool enabled, string settings)
    {
        var item = Read(Task(Everyone, settings: settings), enabled);
        Assert.NotNull(item);
        Assert.Equal(enabled, item.Enabled);
    }

    /// <summary>APP-03: a command without arguments is only the command; signs that XML writes differently are read back.</summary>
    [Fact]
    public void APP_03_a_command_without_arguments_stands_alone()
    {
        var item = Read(Task(Everyone, @"<Exec><Command>C:\Apps\This &amp; That\Tool.exe</Command></Exec>"));
        Assert.NotNull(item);
        Assert.Equal(@"C:\Apps\This & That\Tool.exe", item.Command);
        Assert.Equal(@"C:\Apps\This & That\Tool.exe", item.ExecutablePath);
    }

    /// <summary>APP-03: quotes around the command are not part of the program's path.</summary>
    [Fact]
    public void APP_03_quotes_are_not_part_of_the_program_path()
    {
        var item = Read(Task(Everyone, @"<Exec><Command>""C:\Apps\Made Up\Tool.exe""</Command><Arguments>--tray ""a b""</Arguments></Exec>"));
        Assert.NotNull(item);
        Assert.Equal(@"C:\Apps\Made Up\Tool.exe", item.ExecutablePath);
        Assert.Contains(@"C:\Apps\Made Up\Tool.exe", item.Command);
        Assert.EndsWith(@" --tray ""a b""", item.Command);
    }

    // ---- Scheduled tasks: whose sign-in ----

    /// <summary>APP-03: a trigger that names this user is for this user only.</summary>
    [Fact]
    public void APP_03_a_task_for_this_user_is_this_users()
    {
        var item = Read(Task(For(Me)));
        Assert.NotNull(item);
        Assert.Equal(StartupScope.ThisUser, item.Scope);
    }

    /// <summary>APP-03: a task that starts when somebody else signs in is not this user's.</summary>
    [Fact]
    public void APP_03_a_task_for_someone_else_is_not_listed() => Assert.Null(Read(Task(For(SomeoneElse))));

    /// <summary>APP-03: the user can be written as a name; who it is, is asked, not guessed.</summary>
    [Fact]
    public void APP_03_the_user_named_in_the_task_is_asked_about()
    {
        var asked = new List<string>();
        var item = SignInTask.Read(@"\Vendor\Updater", Task(For(@"MADEUP-PC\somebody")), true, user => { asked.Add(user); return true; });
        Assert.NotNull(item);
        Assert.Equal(StartupScope.ThisUser, item.Scope);
        Assert.Contains(@"MADEUP-PC\somebody", asked);
    }

    /// <summary>APP-03: several sign-in triggers: one for everyone makes it everyone's, in any order; someone else's changes nothing.</summary>
    [Fact]
    public void APP_03_several_triggers_are_read_together()
    {
        Assert.Equal(StartupScope.AllUsers, Read(Task(For(Me) + Everyone))?.Scope);
        Assert.Equal(StartupScope.AllUsers, Read(Task(Everyone + For(Me)))?.Scope);
        Assert.Equal(StartupScope.AllUsers, Read(Task(For(SomeoneElse) + Everyone))?.Scope);
        Assert.Equal(StartupScope.ThisUser, Read(Task(For(SomeoneElse) + For(Me)))?.Scope);
    }

    /// <summary>APP-03: the account a task runs under is not the user whose sign-in starts it.</summary>
    [Fact]
    public void APP_03_the_account_it_runs_under_does_not_decide()
    {
        var other = $"<Principal id=\"Author\"><UserId>{SomeoneElse}</UserId></Principal>";
        var me = $"<Principal id=\"Author\"><UserId>{Me}</UserId></Principal>";
        Assert.Equal(StartupScope.AllUsers, Read(Task(Everyone, principals: other))?.Scope);
        Assert.Equal(StartupScope.ThisUser, Read(Task(For(Me), principals: other))?.Scope);
        Assert.Null(Read(Task(For(SomeoneElse), principals: me)));
    }

    // ---- Scheduled tasks: not at sign-in ----

    /// <summary>APP-03: a sign-in trigger counts unless it is switched off itself; without the word it is on.</summary>
    [Fact]
    public void APP_03_a_trigger_that_is_switched_off_does_not_count()
    {
        const string off = "<LogonTrigger><Enabled>false</Enabled></LogonTrigger>";
        Assert.Null(Read(Task(off)));
        Assert.NotNull(Read(Task("<LogonTrigger />")));
        Assert.Equal(StartupScope.ThisUser, Read(Task(off + For(Me)))?.Scope);
    }

    /// <summary>APP-03: tasks that start with the PC, at a time or on another event do not start at sign-in.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("<BootTrigger><Enabled>true</Enabled></BootTrigger>")]
    [InlineData("<TimeTrigger><StartBoundary>2026-01-01T08:00:00</StartBoundary><Enabled>true</Enabled></TimeTrigger>")]
    [InlineData("<CalendarTrigger><StartBoundary>2026-01-01T08:00:00</StartBoundary><Enabled>true</Enabled><ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay></CalendarTrigger>")]
    [InlineData("<IdleTrigger><Enabled>true</Enabled></IdleTrigger>")]
    public void APP_03_other_triggers_do_not_count(string trigger)
    {
        Assert.Null(Read(Task(trigger)));
        Assert.NotNull(Read(Task(trigger + Everyone))); // next to one for sign-in they do no harm
    }

    /// <summary>APP-03: a task that starts no program is no entry.</summary>
    [Fact]
    public void APP_03_a_task_without_a_program_is_not_listed()
    {
        const string com = "<ComHandler><ClassId>{00000000-0000-0000-0000-000000000001}</ClassId></ComHandler>";
        Assert.Null(Read(Task(Everyone, "")));
        Assert.Null(Read(Task(Everyone, com)));
        Assert.Null(Read(Task(Everyone, "<Exec><Arguments>--quiet</Arguments></Exec>")));
        Assert.Equal(@"C:\Apps\Updater.exe", Read(Task(Everyone, com + Program))?.ExecutablePath);
    }

    // ---- Scheduled tasks: broken or hostile text ----

    /// <summary>APP-03: text that is no task gives no entry and no error.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a task")]
    [InlineData("<Task")]
    [InlineData("<html><body>Hello</body></html>")]
    [InlineData("<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"/>")]
    [InlineData("<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Triggers><LogonTrigger></Triggers></Task>")]
    [InlineData("<Task>\0</Task>")]
    public void APP_03_broken_text_gives_no_entry(string xml) => Assert.Null(Read(xml));

    /// <summary>APP-03: a task cut off anywhere gives no entry and no error.</summary>
    [Fact]
    public void APP_03_a_task_cut_off_anywhere_gives_no_entry()
    {
        var whole = Task(Everyone).TrimEnd();
        for (var length = 0; length < whole.Length; length += 7) Assert.Null(Read(whole[..length]));
    }

    /// <summary>APP-03: a task never brings text of its own making into the list: with a DOCTYPE it is not read at all.</summary>
    [Fact]
    public void APP_03_a_task_with_a_doctype_is_refused()
    {
        string With(string doctype, string command) =>
            Task(Everyone, $"<Exec><Command>{command}</Command></Exec>").Replace("<Task ", doctype + "<Task ");

        Assert.Null(Read(With("<!DOCTYPE Task [<!ENTITY a \"C:\\Apps\\Hidden.exe\">]>", "&a;")));

        // Entities made of entities grow until the memory is full.
        var bomb = "<!DOCTYPE Task [<!ENTITY a0 \"aaaaaaaaaa\">"
            + string.Concat(Enumerable.Range(1, 12).Select(i => $"<!ENTITY a{i} \"{string.Concat(Enumerable.Repeat($"&a{i - 1};", 10))}\">")) + "]>";
        Assert.Null(Read(With(bomb, "&a12;")));

        // A file of this PC pulled into the task.
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, "secret");
            Assert.Null(Read(With($"<!DOCTYPE Task [<!ENTITY f SYSTEM \"{new Uri(file).AbsoluteUri}\">]>", "&f;")));
        }
        finally
        {
            File.Delete(file);
        }
    }

    // ---- Which entries Cetox may switch ----

    private static StartupItem Item(StartupSource source, string? key = "Made up", bool stateKnown = true, bool enabled = true) =>
        new("Made up", @"C:\Apps\Tool.exe", @"C:\Apps\Tool.exe", StartupScope.ThisUser, source, enabled, null, null, true, key, StateKnown: stateKnown);

    /// <summary>APP-03: entries with an official switch can be switched, whether they are on or off now.</summary>
    [Theory]
    [InlineData(StartupSource.RegistryRun)]
    [InlineData(StartupSource.StartupFolder)]
    [InlineData(StartupSource.ScheduledTask)]
    public void APP_03_entries_with_an_official_switch_can_be_switched(StartupSource source)
    {
        Assert.True(Item(source).CanSwitch);
        Assert.True(Item(source, enabled: false).CanSwitch);
        Assert.False(Item(source, key: null).CanSwitch);
    }

    /// <summary>APP-03: Windows has no official switch for Store apps that other programs may use.</summary>
    [Fact]
    public void APP_03_store_apps_are_never_switched_by_cetox()
    {
        Assert.False(Item(StartupSource.StoreApp).CanSwitch);
        Assert.False(Item(StartupSource.StoreApp, enabled: false).CanSwitch);
        Assert.False(Item(StartupSource.StoreApp, key: null).CanSwitch);
    }

    /// <summary>NEV-06: what is not known to be on or off is not offered as something to turn off or on.</summary>
    [Fact]
    public void NEV_06_an_entry_with_an_unknown_state_is_not_switched() =>
        Assert.All(Enum.GetValues<StartupSource>(), s => Assert.False(Item(s, stateKnown: false, enabled: false).CanSwitch));

    // ---- The words ----

    /// <summary>APP-03: Store apps and scheduled tasks are named as such in the list.</summary>
    [Fact]
    public void APP_03_the_kind_of_entry_is_named()
    {
        Assert.Matches("(?i)store app", T.StartupKind(StartupSource.StoreApp));
        Assert.Matches("(?i)scheduled task", T.StartupKind(StartupSource.ScheduledTask));
    }

    /// <summary>NEV-06: each source that could not be read is named, once, and never called empty.</summary>
    [Fact]
    public void NEV_06_every_source_that_could_not_be_read_is_named_once()
    {
        var words = new Dictionary<StartupSource, string>
        {
            [StartupSource.RegistryRun] = "registry",
            [StartupSource.StartupFolder] = "startup folder",
            [StartupSource.StoreApp] = "store app",
            [StartupSource.ScheduledTask] = "scheduled task",
        };
        int Count(StartupSource source, string text) => Regex.Count(text, words[source], RegexOptions.IgnoreCase);

        var all = Enum.GetValues<StartupSource>();
        foreach (var source in all)
        {
            var text = T.StartupUnread([source]);
            Assert.All(all, other => Assert.Equal(other == source ? 1 : 0, Count(other, text)));
            Assert.Matches("(?i)not be read", text);
            Assert.DoesNotMatch(@"(?i)\b(none|nothing|no entries|no programs)\b", text);
        }
        // Two Startup folders and several registry lists: the same source can fail more than once.
        var together = T.StartupUnread([.. all, .. all]);
        Assert.All(all, source => Assert.Equal(1, Count(source, together)));
    }

    /// <summary>The number of batches still held is said in good English.</summary>
    [Fact]
    public void NEV_06_more_held_batches_are_counted_in_words()
    {
        Assert.Equal("1 more batch", T.HeldMore(1));
        Assert.Equal("3 more batches", T.HeldMore(3));
    }

    /// <summary>NEV-06: "If removed: Nothing: ..." would say that nothing happens, before it says what does.</summary>
    [Fact]
    public void NEV_06_no_cleanup_place_says_that_nothing_is_lost_and_then_what() =>
        Assert.All(T.CleanupPlaces, p => Assert.False(p.Value.Loss.StartsWith("Nothing:", StringComparison.OrdinalIgnoreCase), p.Key));
}
