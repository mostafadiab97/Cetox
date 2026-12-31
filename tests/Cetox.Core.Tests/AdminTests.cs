using System.Text;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The administrator helper's checks (FR-16, 0.9 plan section 6): the plan as approved, the fixed list only.</summary>
public sealed class AdminTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly Dictionary<string, string> Tokens = new() { ["Windows"] = @"C:\Windows" };
    private static readonly DateTime Old = Now.UtcDateTime.AddDays(-3);

    private static PlannedFile F(string path, string place = "windows-temp", string root = @"C:\Windows\Temp", DateTime? changed = null) =>
        new(path, 10, changed ?? Old, place, root);

    private static CleanupPlan Plan(params PlannedFile[] files) => new("a1", RemoveWay.Permanent, null, files, Now, Confirmed: true);

    [Fact]
    public void Files_in_the_fixed_places_are_accepted()
    {
        Assert.Null(AdminCatalog.Refuse(F(@"C:\Windows\Temp\x\old.tmp"), Tokens, Now));
        Assert.Null(AdminCatalog.Refuse(F(@"C:\Windows\SoftwareDistribution\Download\abc\u.cab", "update-downloads", @"C:\Windows\SoftwareDistribution\Download"), Tokens, Now));
        Assert.Null(AdminCatalog.Refuse(F(@"C:\Windows\MEMORY.DMP", "memory-dumps", @"C:\Windows"), Tokens, Now));
    }

    // Requirement: ADM-04
    [Theory]
    [InlineData(@"C:\Windows\System32\kernel32.dll", "windows-temp", @"C:\Windows\Temp")]          // outside its place
    [InlineData(@"C:\Windows\Temp\..\System32\kernel32.dll", "windows-temp", @"C:\Windows\Temp")]  // ".." refused
    [InlineData(@"C:\Windows\System32\x.dll", "windows-temp", @"C:\Windows\System32")]             // root not of the list
    [InlineData(@"C:\Windows\notepad.exe", "memory-dumps", @"C:\Windows")]                        // only MEMORY.DMP itself
    [InlineData(@"C:\Users\someone\Documents\a.docx", "user-temp", @"C:\Users\someone\Documents")] // not an admin place
    [InlineData(@"\\server\share\Temp\a.tmp", "windows-temp", @"\\server\share\Temp")]            // not a local path
    public void Anything_else_is_refused(string path, string place, string root) =>
        Assert.NotNull(AdminCatalog.Refuse(F(path, place, root), Tokens, Now));

    [Fact]
    public void Windows_temp_files_must_be_a_day_old()
    {
        Assert.NotNull(AdminCatalog.Refuse(F(@"C:\Windows\Temp\new.tmp", changed: Now.UtcDateTime.AddHours(-2)), Tokens, Now));
    }

    private static string? Check(CleanupPlan plan, params PlannedFile[] listed) =>
        AdminProtocol.Check(AdminProtocol.PlanBytes(plan), listed, Tokens, Now, out _);

    /// <summary>Review X-03: the helper runs only files it listed itself in the same run, unchanged in every field.</summary>
    [Fact]
    public void Only_files_this_helper_listed_itself_are_accepted()
    {
        var a = F(@"C:\Windows\Temp\old.tmp");
        var b = F(@"C:\Windows\Temp\other.tmp");
        Assert.Null(AdminProtocol.Check(AdminProtocol.PlanBytes(Plan(a)), [a, b], Tokens, Now, out var plan));
        Assert.Equal(a, Assert.Single(plan!.Files));
        Assert.NotNull(Check(Plan(a)));                                                   // nothing was listed
        Assert.NotNull(Check(Plan(a, F(@"C:\Windows\Temp\evil.tmp")), a, b));            // one that was not listed
        Assert.NotNull(Check(Plan(a with { Size = 11 }), a));                             // changed on the way
        Assert.NotNull(Check(Plan(a with { ChangedUtc = Old.AddDays(-1) }), a));
        Assert.NotNull(Check(Plan(a with { Root = @"C:\Windows" }), a));
        Assert.NotNull(Check(Plan(a, a), a));                                             // twice
        Assert.NotNull(AdminProtocol.Check(Encoding.UTF8.GetBytes("{}"), [a], Tokens, Now, out _));
        Assert.NotNull(AdminProtocol.Check([], [a], Tokens, Now, out _));
    }

    /// <summary>Review X-10: these fields belong to the user's own files, never to a helper plan.</summary>
    [Fact]
    public void Fields_of_other_plans_are_refused_even_when_listed()
    {
        foreach (var f in new[] { F(@"C:\Windows\Temp\old.tmp") with { KeepCopy = @"C:\x" }, F(@"C:\Windows\Temp\old.tmp") with { CopyFolder = @"C:\x" },
                     F(@"C:\Windows\Temp\old.tmp") with { UserChose = true } })
            Assert.NotNull(Check(Plan(f), f));
    }

    [Fact]
    public void A_folder_a_program_started_to_use_since_the_list_is_refused()
    {
        var inside = F(@"C:\Windows\Temp\Setup1\deep\old.tmp");
        var direct = F(@"C:\Windows\Temp\old.tmp");
        var asked = new List<string>();
        string? With(bool used) => AdminProtocol.Check(AdminProtocol.PlanBytes(Plan(inside, direct)), [inside, direct], Tokens, Now, out _,
            inUse: folder => { asked.Add(folder); return used; });
        Assert.Null(With(false));
        Assert.Equal([@"C:\Windows\Temp\Setup1"], asked); // only the direct sub-folder, as when listing
        Assert.NotNull(With(true));
    }

    [Fact]
    public void A_name_that_does_not_survive_the_pipe_is_left_out_of_the_list()
    {
        var good = F(@"C:\Windows\Temp\old.tmp");
        Assert.Equal([good], AdminProtocol.Sendable([good, F("C:\\Windows\\Temp\\bad\uD800.tmp")]));
    }

    [Fact]
    public void A_line_longer_than_the_limit_is_not_read()
    {
        Assert.Equal("abc", AdminProtocol.ReadLimited(new StringReader("abc\r\ndef"), 5));
        Assert.Equal("abcde", AdminProtocol.ReadLimited(new StringReader("abcde\n"), 5));
        Assert.Null(AdminProtocol.ReadLimited(new StringReader("abcdef\n"), 5));
        Assert.Null(AdminProtocol.ReadLimited(new StringReader(""), 5));
    }

    // Requirement: ADM-04
    [Fact]
    public void One_file_outside_the_list_refuses_the_whole_plan()
    {
        var plan = Plan(F(@"C:\Windows\Temp\old.tmp"), F(@"C:\Windows\System32\drivers\etc\hosts", root: @"C:\Windows\System32"));
        Assert.NotNull(Check(plan, [.. plan.Files])); // even if the list had held it
    }

    [Fact]
    public void Only_permanent_deletion_of_a_confirmed_plan()
    {
        foreach (var plan in new[]
                 {
                     Plan(F(@"C:\Windows\Temp\old.tmp")) with { Way = RemoveWay.RecycleBin },
                     Plan(F(@"C:\Windows\Temp\old.tmp")) with { Way = RemoveWay.HoldingArea, HoldingDrive = "D:" },
                     Plan(F(@"C:\Windows\Temp\old.tmp")) with { Confirmed = false },
                 })
        {
            Assert.NotNull(Check(plan, [.. plan.Files]));
        }
    }

    [Fact]
    public void Messages_survive_the_pipe_and_junk_is_ignored()
    {
        var m = AdminProtocol.Read(AdminProtocol.Write(new("log", "{\"a\":1}")));
        Assert.Equal(new AdminProtocol.Message("log", "{\"a\":1}"), m);
        Assert.Null(AdminProtocol.Read("not json"));
        var files = new[] { F(@"C:\Windows\Temp\old.tmp") };
        Assert.Equal(files, AdminProtocol.FilesFrom(AdminProtocol.FilesJson(files)));
    }
}

/// <summary>Program Files leftovers (0.9 plan section 6, Q46 A): found by strict rules, Recycle Bin only.</summary>
public sealed class ProgramLeftoverTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly Dictionary<string, string> Tokens = new() { ["Windows"] = @"C:\Windows" };
    private const string Gone = @"C:\Program Files\GoneTool";

    [Theory]
    [InlineData(@"C:\Program Files\GoneTool", true)]
    [InlineData(@"C:\Program Files\Microsoft Office", false)]    // Windows' and Microsoft's own: never
    [InlineData(@"C:\Program Files\WindowsPowerShell", false)]
    [InlineData(@"C:\Program Files\Common Files", false)]        // shared by many programs
    [InlineData(@"C:\Program Files\Notion", false)]              // an installed program's name
    [InlineData(@"C:\Program Files\Acme Tools", false)]          // its publisher
    [InlineData(@"C:\Program Files\Quiet App", false)]           // a service runs from inside it
    [InlineData(@"C:\Program Files\Vendor", false)]              // an install location lies inside it
    public void Only_folders_nothing_still_uses_are_candidates(string folder, bool expected)
    {
        string[] installed = ["Notion", "Acme Tools Inc."];
        string[] used = [@"C:\Program Files\Quiet App\svc.exe", @"C:\Program Files\Vendor\Product 2"];
        Assert.Equal(expected, AdminCatalog.MaybeProgramLeftover(folder, installed, used));
    }

    private static string? Check(RemoveWay way, params PlannedFile[] files) => AdminProtocol.Check(
        AdminProtocol.PlanBytes(new CleanupPlan("p1", way, null, files, Now, Confirmed: true)), files, Tokens, Now, out _, () => [Gone]);

    private static PlannedFile F(string path, string root = Gone, string place = AdminCatalog.ProgramLeftovers) =>
        new(path, 10, Now.UtcDateTime.AddDays(-400), place, root, UserChose: true);

    [Fact]
    public void Leftovers_go_only_to_the_Recycle_Bin_and_only_from_folders_the_helper_finds_itself()
    {
        Assert.Null(Check(RemoveWay.RecycleBin, F(Gone + @"\a.dll")));
        Assert.NotNull(Check(RemoveWay.Permanent, F(Gone + @"\a.dll")));
        Assert.NotNull(Check(RemoveWay.RecycleBin, F(@"C:\Program Files\Kept\a.dll", @"C:\Program Files\Kept")));
        Assert.NotNull(Check(RemoveWay.RecycleBin, F(Gone + @"\a.dll"), F(@"C:\Windows\Temp\x.tmp", @"C:\Windows\Temp", "windows-temp")));
        // Fields that would make the runner do more than the review showed (review X-10).
        Assert.NotNull(Check(RemoveWay.RecycleBin, F(Gone + @"\a.dll") with { KeepCopy = @"C:\x" }));
        Assert.NotNull(Check(RemoveWay.RecycleBin, F(Gone + @"\a.dll") with { CopyFolder = Gone }));
    }
}

/// <summary>Old drivers (0.9 plan section 6): only replaced packages that no device uses; never the newest.</summary>
public sealed class OldDriverTests
{
    [Theory]
    [InlineData(0, "Battery saver")]
    [InlineData(1, "Best power efficiency")]
    [InlineData(2, "Balanced")]
    [InlineData(3, "Best performance")]
    [InlineData(4, "Best performance")]
    [InlineData(5, "Game mode")]
    [InlineData(9, null)]
    public void Power_modes_are_named_by_the_documented_numbers(int mode, string? name) =>
        Assert.Equal(name, Cetox.Core.Tweaks.PowerModes.Name(Texts.English, mode));

    private static DriverPackage P(string inf, string original, int year, string version = "1.0", string provider = "Acme", string cls = "Display") =>
        new(inf, original, provider, cls, new DateTime(year, 1, 1), Version.Parse(version), 1000);

    // Requirement: ADM-05
    [Fact]
    public void Replaced_unused_packages_are_offered_and_the_newest_or_used_ones_never()
    {
        var packages = new[]
        {
            P("oem1.inf", "gpu.inf", 2022), P("oem2.inf", "gpu.inf", 2023), P("oem3.inf", "gpu.inf", 2024), // two old, one new
            P("oem4.inf", "net.inf", 2020),                                                           // only one: kept
            P("oem5.inf", "gpu.inf", 2021, provider: "Other"),                                        // another provider
            P("oem6.inf", "audio.inf", 2024, "2.0"), P("oem7.inf", "audio.inf", 2024, "2.0"),         // same version twice
        };
        var offered = OldDrivers.Candidates(packages, inUse: ["oem2.inf"]).Select(p => p.Inf).ToList();
        Assert.Equal(["oem1.inf"], offered); // oem2 is used by a device; oem3 is the newest; oem6/7 are equal
    }

    [Theory]
    [InlineData("oem12.inf", true)]
    [InlineData("OEM3.INF", true)]
    [InlineData(@"..\oem1.inf", false)]
    [InlineData("nvlddmkm.inf", false)]
    [InlineData(@"C:\Windows\INF\oem1.inf", false)]
    public void Only_published_names_are_accepted(string inf, bool ok) => Assert.Equal(ok, OldDrivers.IsPublishedName(inf));
}

/// <summary>Admin actions on a standard account (D-056): the helper runs as the administrator who typed their name and
/// password into Windows' prompt and answers only the pipe of the window's own account.</summary>
public sealed class StandardAccountTests
{
    private const string Window = "S-1-5-21-1111111111-2222222222-3333333333-1001", Admin = "S-1-5-21-1111111111-2222222222-3333333333-500";
    private const string Administrators = "S-1-5-32-544", Stranger = "S-1-5-21-9999999999-8888888888-7777777777-1002";

    [Fact]
    public void The_helper_answers_its_own_window_and_nobody_else()
    {
        Assert.True(AdminProtocol.PipeOwnerAccepted(Window, Admin, Administrators, Window));           // standard account
        Assert.True(AdminProtocol.PipeOwnerAccepted(Admin, Admin, Administrators, Admin));             // administrator account
        Assert.True(AdminProtocol.PipeOwnerAccepted(Administrators, Admin, Administrators, null));     // window already elevated
        Assert.False(AdminProtocol.PipeOwnerAccepted(Stranger, Admin, Administrators, Window));        // another user's pipe
        Assert.False(AdminProtocol.PipeOwnerAccepted(Window, Admin, Administrators, null));            // not named on the command line
    }

    [Theory]
    [InlineData("S-1-5-21-1111111111-2222222222-3333333333-1001", true)]
    [InlineData("S-1-12-1-1111111111-2222222222-3333333333-4444444444", true)]   // work or school account
    [InlineData("S-1-5-32-544", false)]
    [InlineData("S-1-5-18", false)]
    [InlineData("S-1-5-21-1 && calc", false)]
    public void Only_user_SIDs_are_taken_from_the_command_line(string sid, bool ok) => Assert.Equal(ok, AdminProtocol.IsUserSid(sid));
}
