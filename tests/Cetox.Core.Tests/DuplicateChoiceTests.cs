using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>
/// Duplicates in the review (FR-15, Q45 A, inbox 37), over many cases at once: every pair of places (Downloads,
/// Documents, Desktop, Pictures, a folder outside the user folder, another drive, Documents kept in OneDrive), both
/// directions, single files and whole copied folders with sub-folders, groups of 2 and of 3 copies, and "Keep this
/// one" pressed on each copy in turn. The same rules every time: exactly one copy stays; every other copy Cetox may
/// touch can be ticked; a copy it may never touch says why; a plan of all ticks never removes the copy that stays.
/// </summary>
public sealed class DuplicateChoiceTests
{
    private const string User = @"C:\Users\Alex";
    private static readonly string[] Main = [User + @"\Documents", User + @"\Pictures"];
    private static readonly Dictionary<string, string> Places = new()
    {
        ["Downloads"] = User + @"\Downloads",
        ["Documents"] = User + @"\Documents",
        ["Desktop"] = User + @"\Desktop",
        ["Pictures"] = User + @"\Pictures",
        ["Outside"] = @"C:\Data",
        ["OtherDrive"] = @"D:\Stuff",
        ["OneDriveDocuments"] = User + @"\OneDrive\Documents",
    };

    /// <summary>As on a real PC: OneDrive protected; the personal folders only for a file the user ticked.</summary>
    private static readonly SafetyGuard Guard = new([User + @"\OneDrive"], [User, @"C:\Users"],
        personal: [User + @"\Documents", User + @"\Pictures", User + @"\Desktop", User + @"\Downloads"]);

    private static readonly DateTime Old = new(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    public static IEnumerable<object[]> Cases()
    {
        var names = Places.Keys.ToList();
        foreach (var a in names)
            foreach (var b in names.Where(n => n != a))
                foreach (var folderCopy in new[] { false, true })
                {
                    yield return [new[] { a, b }, folderCopy];
                    foreach (var c in names.Where(n => n != a && n != b).Take(2)) yield return [new[] { a, b, c }, folderCopy];
                }
    }

    private static DuplicateGroup Group(string[] places, bool folderCopy, int id)
    {
        // A folder copy: "Holiday\Day 2\IMG_0042.jpg" in each place; else one file. The first place holds the original
        // (old), later ones copies made today (Explorer keeps the write time and gives a new creation time).
        var relative = folderCopy ? @"Holiday\Day 2\IMG_0042.jpg" : "report.pdf";
        var files = places.Select((p, i) => new PlannedFile(Places[p] + @"\" + relative, 5_000_000, i == 0 ? Old : DateTime.UtcNow,
            "duplicates", Places[p], UserChose: true)).ToList();
        var keeper = DuplicateRules.Keeper(files.Select(f => f.Path).ToList(), p => files.First(f => f.Path == p).ChangedUtc, Main);
        return new DuplicateGroup(id, 5_000_000, files.Select(f => f.Path).ToList(), files.First(f => f.Path == keeper), files);
    }

    // Requirement: DUP-04
    [Theory]
    [MemberData(nameof(Cases))]
    public void Exactly_one_copy_stays_and_every_other_one_can_be_ticked_unless_Cetox_may_never_touch_it(string[] places, bool folderCopy)
    {
        var group = Group(places, folderCopy, 1);
        var choice = new DuplicateChoice(group, [], Guard.Refuse);
        Assert.Equal(places.Length, choice.Copies.Count);
        foreach (var pressed in choice.Copies.Prepend(choice.Keeper).ToList())
        {
            Assert.True(choice.Keep(pressed));
            Assert.Equal(pressed, choice.Keeper);
            foreach (var copy in choice.Copies)
            {
                var mayTouch = Guard.Refuse(group.Files!.First(f => f.Path == copy) with { KeepCopy = pressed }) is null;
                if (copy == pressed)
                    Assert.False(choice.CanTick(copy), "the copy that stays has no tick box");
                else
                {
                    Assert.Equal(mayTouch, choice.CanTick(copy));
                    Assert.Equal(mayTouch, choice.WhyNot(copy) is null); // no tick box: the line says why
                }
            }
            var plan = choice.Copies.Select(choice.Offer).OfType<PlannedFile>().ToList();
            Assert.All(plan, f => Assert.Equal(pressed, f.KeepCopy));
            Assert.False(DuplicateRules.RemovesAKeptCopy(plan));
            Assert.All(plan, f => Assert.Null(Guard.Refuse(f)));
        }
    }

    [Fact]
    public void The_owners_case_a_folder_copied_from_Downloads_into_Documents()
    {
        // Many groups, each a file in Downloads\Project\… and its copy in Documents\Project\…; "Keep this one" on the
        // Downloads copy: the Documents copy must get a tick box.
        for (var i = 0; i < 40; i++)
        {
            var rel = $@"Project\part {i % 5}\file {i}.bin";
            var original = new PlannedFile(Places["Downloads"] + @"\" + rel, 20_000_000, Old, "duplicates", Places["Downloads"], UserChose: true);
            var copy = new PlannedFile(Places["Documents"] + @"\" + rel, 20_000_000, DateTime.UtcNow, "duplicates", Places["Documents"], UserChose: true);
            var keeper = DuplicateRules.Keeper([original.Path, copy.Path], p => p == original.Path ? original.ChangedUtc : copy.ChangedUtc, Main);
            Assert.Equal(copy.Path, keeper); // the copy in Documents stays at first
            var choice = new DuplicateChoice(new DuplicateGroup(i, copy.Size, [original.Path, copy.Path], copy, [original, copy]), [], Guard.Refuse);
            Assert.True(choice.CanTick(original.Path));
            choice.Keep(original.Path);
            Assert.True(choice.CanTick(copy.Path), "after Keep this one on the Downloads copy, the Documents copy is offered");
            Assert.False(choice.CanTick(original.Path));
        }
    }

    [Fact]
    public void Keeping_a_copy_that_is_not_in_the_group_changes_nothing()
    {
        var choice = new DuplicateChoice(Group(["Downloads", "Documents"], false, 1), [], Guard.Refuse);
        var before = choice.Keeper;
        Assert.False(choice.Keep(@"C:\Windows\System32\kernel32.dll"));
        Assert.Equal(before, choice.Keeper);
    }
}
