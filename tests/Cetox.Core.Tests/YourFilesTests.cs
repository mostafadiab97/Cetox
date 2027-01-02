using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The user's own files (FR-15): the copy that stays (Q45 A), personal folders, leftovers kept 30 days (Q46 A).</summary>
public sealed class YourFilesTests
{
    /// <summary>Review of 0.17.1, 4: files that could not be compared lose their warning never without a word.</summary>
    // Requirement: DUP-11, NEV-06
    [Fact]
    public void Ticked_files_that_could_not_be_compared_are_named()
    {
        PlannedFile Old(string name) => new(@"C:\Users\Alex\Downloads\" + name, 9, DateTime.UnixEpoch, Cetox.Core.Cleanup.CleanupCatalog.OldDownloads, @"C:\Users\Alex\Downloads", UserChose: true);
        PlannedFile[] planned = [Old("a.iso"), Old("locked.iso")];
        var copies = new LastCopies((path, _, _) => path.Contains("locked", StringComparison.Ordinal) ? null : "same");
        Assert.Empty(copies.NotCompared(planned)); // nothing was read yet
        Assert.Empty(copies.Find(planned, [], CancellationToken.None));
        Assert.Equal(planned, Assert.Single(copies.NotCompared(planned)));
        Assert.Contains("could not compare", Texts.English.NoCopyNotCompared("x"), StringComparison.Ordinal);
    }

    /// <summary>Review of 0.17.1, 3: documents with such names, and folder names of more than one word.</summary>
    // Requirement: DUP-08
    [Theory]
    [InlineData(@"Passwords.xlsx", true)]
    [InlineData(@"My Passwords.pdf", true)]
    [InlineData(@"notes.md", true)]
    [InlineData(@"key.pem", true)]
    [InlineData(@"My Notes\a.txt", true)]
    [InlineData(@"MyNotes\a.txt", true)]
    [InlineData(@"Mail Archive\1.txt", true)]
    [InlineData(@"UserPasswords\x.bin", true)]
    [InlineData(@"Release Notes.txt", false)]
    [InlineData(@"docs\ReleaseNotes.html", false)]
    [InlineData(@"README.md", false)]
    [InlineData(@"manual.pdf", false)]
    [InlineData(@"icons\save.png", false)]
    [InlineData(@"cacert.pem", false)]
    public void Names_of_own_data_are_told_from_those_of_a_program(string file, bool own) =>
        Assert.Equal(own, Cetox.Core.Cleanup.OwnData.Holds(@"C:\Gone\Tool", @"C:\Gone\Tool\" + file));

    private static readonly DateTime Old = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly string[] Main = [@"C:\Users\u\Documents", @"C:\Users\u\Pictures"];

    // Requirement: DUP-03
    [Fact]
    public void The_copy_in_a_main_folder_stays_otherwise_the_oldest()
    {
        var times = new Dictionary<string, DateTime>
        {
            [@"C:\Users\u\Downloads\a.iso"] = Old,
            [@"C:\Users\u\Documents\a.iso"] = Old.AddDays(10),
            [@"C:\Users\u\Desktop\a.iso"] = Old.AddDays(5),
        };
        Assert.Equal(@"C:\Users\u\Documents\a.iso", DuplicateRules.Keeper(times.Keys.ToList(), p => times[p], Main));
        var outside = times.Keys.Where(k => !k.Contains("Documents", StringComparison.Ordinal)).ToList();
        Assert.Equal(@"C:\Users\u\Downloads\a.iso", DuplicateRules.Keeper(outside, p => times[p], Main)); // the oldest
    }

    // Requirement: NEV-02
    [Fact]
    public void A_plan_may_never_remove_a_copy_that_stays()
    {
        var keep = @"C:\Users\u\Documents\a.iso";
        PlannedFile F(string p, string? k = null) => new(p, 1, Old, "duplicates", @"C:\Users\u", UserChose: true, KeepCopy: k);
        Assert.False(DuplicateRules.RemovesAKeptCopy([F(@"C:\Users\u\Desktop\a.iso", keep)]));
        Assert.True(DuplicateRules.RemovesAKeptCopy([F(@"C:\Users\u\Desktop\a.iso", keep), F(keep)]));
    }

    [Fact]
    public void Personal_folders_are_touched_only_for_a_file_the_user_ticked_and_OneDrive_never()
    {
        var guard = new SafetyGuard([@"C:\Users\u\OneDrive"], [@"C:\Users\u"], personal: [@"C:\Users\u\Documents"]);
        PlannedFile F(string p, bool chose) => new(p, 1, Old, "big-old-files", @"C:\Users\u\Documents", UserChose: chose);
        Assert.NotNull(guard.Refuse(F(@"C:\Users\u\Documents\big.iso", chose: false)));
        Assert.Null(guard.Refuse(F(@"C:\Users\u\Documents\big.iso", chose: true)));
        var inOneDrive = new PlannedFile(@"C:\Users\u\OneDrive\big.iso", 1, Old, "big-old-files", @"C:\Users\u\OneDrive", UserChose: true);
        Assert.NotNull(guard.Refuse(inOneDrive));
    }

    // Requirement: HLD-04
    [Fact]
    public void A_batch_with_its_own_keep_time_is_due_only_after_it()
    {
        var now = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
        var leftovers = new HeldBatch("b1", "D:", now.AddDays(-10), 1, 1, KeepDays: 30);
        var ordinary = new HeldBatch("b2", "D:", now.AddDays(-10), 1, 1);
        var due = HoldingExpiry.Expired([leftovers, ordinary], now, days: 7);
        Assert.Equal(["b2"], due.Select(b => b.Id));
        Assert.Single(HoldingExpiry.Expired([leftovers with { Made = now.AddDays(-31) }], now, days: 7));
        Assert.Single(HoldingExpiry.Expired([leftovers with { Made = now.AddDays(-50) }], now, days: 45)); // the longer one wins
    }
}
