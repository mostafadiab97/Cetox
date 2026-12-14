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

    [Fact]
    public void A_plan_changed_after_approval_is_refused_and_a_good_one_runs()
    {
        var bytes = AdminProtocol.PlanBytes(Plan(F(@"C:\Windows\Temp\old.tmp")));
        var hash = AdminProtocol.Hash(bytes);
        Assert.Null(AdminProtocol.Check(bytes, hash, Tokens, Now, out var plan));
        Assert.Equal(@"C:\Windows\Temp\old.tmp", Assert.Single(plan!.Files).Path);

        var changed = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("old.tmp", "evil.tmp", StringComparison.Ordinal));
        Assert.Equal("the plan was changed after your approval", AdminProtocol.Check(changed, hash, Tokens, Now, out _));
    }

    [Fact]
    public void One_file_outside_the_list_refuses_the_whole_plan()
    {
        var bytes = AdminProtocol.PlanBytes(Plan(F(@"C:\Windows\Temp\old.tmp"), F(@"C:\Windows\System32\drivers\etc\hosts", root: @"C:\Windows\System32")));
        Assert.NotNull(AdminProtocol.Check(bytes, AdminProtocol.Hash(bytes), Tokens, Now, out _));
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
            var bytes = AdminProtocol.PlanBytes(plan);
            Assert.NotNull(AdminProtocol.Check(bytes, AdminProtocol.Hash(bytes), Tokens, Now, out _));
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
