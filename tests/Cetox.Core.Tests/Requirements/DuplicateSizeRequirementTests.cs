using System.Text.RegularExpressions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>DUP-10: the user chooses from which size single duplicates are listed (1, 5, 10 or 50 MB; 10 at first), and the
/// page says the chosen size. Written from the requirement, before the code (D-079).</summary>
public sealed class DuplicateSizeRequirementTests : IDisposable
{
    private const long FolderMin = 100_000;
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-size-" + Guid.NewGuid().ToString("N")[..8]);

    public DuplicateSizeRequirementTests()
    {
        foreach (var place in Places) Directory.CreateDirectory(place);
    }

    private string[] Places => [Path.Join(_root, "Downloads"), Path.Join(_root, "Documents")];

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>The same file in both places; the first byte makes each pair its own.</summary>
    private void Pair(string name, long size, byte first)
    {
        foreach (var place in Places)
        {
            var path = Path.Join(place, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var file = File.Create(path);
            file.WriteByte(first);
            file.SetLength(size);
        }
    }

    /// <summary>The number with "MB" behind it, and not as a part of another number (5 is not in "50 MB").</summary>
    private static void Says(int mb, string text) => Assert.Matches($@"(?<![\d.,]){mb}\s?MB\b", text);

    /// <summary>DUP-10: exactly the four sizes of the entry; 10 at first.</summary>
    [Fact]
    public void DUP_10_offers_1_5_10_and_50_MB_and_starts_with_10()
    {
        Assert.Equal([1, 5, 10, 50], DuplicateSizes.Choices);
        Assert.Equal(10, DuplicateSizes.DefaultMb);
        Assert.Equal(10, DuplicateSizes.Chosen(null));
    }

    /// <summary>DUP-10: a remembered choice is kept.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(50)]
    public void DUP_10_a_remembered_choice_is_used(int mb) => Assert.Equal(mb, DuplicateSizes.Chosen(mb));

    /// <summary>DUP-10: anything that was never offered (a damaged settings file) is 10 again.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    [InlineData(2)]
    [InlineData(11)]
    [InlineData(100)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void DUP_10_a_size_that_was_never_offered_is_10_again(int stored) => Assert.Equal(10, DuplicateSizes.Chosen(stored));

    /// <summary>DUP-10: MB as Windows Explorer counts them.</summary>
    [Theory]
    [InlineData(1, 1_048_576L)]
    [InlineData(5, 5_242_880L)]
    [InlineData(10, 10_485_760L)]
    [InlineData(50, 52_428_800L)]
    [InlineData(4096, 4_294_967_296L)]
    public void DUP_10_MB_are_counted_as_Windows_does(int mb, long bytes) => Assert.Equal(bytes, DuplicateSizes.Bytes(mb));

    /// <summary>DUP-10: "from" 5 MB holds a file of exactly 5 MB and not one a byte smaller.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void DUP_10_a_file_of_exactly_the_chosen_size_is_listed_and_a_smaller_one_not(int mb)
    {
        var from = DuplicateSizes.Bytes(mb);
        Pair("exact.bin", from, 1);
        Pair("bigger.bin", from + 1, 2);
        Pair("smaller.bin", from - 1, 3);
        var found = CleanupMeasurer.FindDuplicates(Places, from, FolderMin);
        Assert.Equal(new[] { from, from + 1 }, found.Files.Select(f => f.Size).Order());
        Assert.Empty(found.Folders);
    }

    /// <summary>DUP-10: a bigger choice lists less, a smaller one more, over the same files.</summary>
    [Fact]
    public void DUP_10_the_choice_decides_how_many_are_listed()
    {
        Pair("two.bin", 2L << 20, 1);
        Pair("seven.bin", 7L << 20, 2);
        Pair("twelve.bin", 12L << 20, 3);
        int Listed(int mb) => CleanupMeasurer.FindDuplicates(Places, DuplicateSizes.Bytes(mb), FolderMin).Files.Count;
        Assert.Equal([3, 2, 1, 0], DuplicateSizes.Choices.Select(Listed));
    }

    /// <summary>DUP-10, DUP-02: the choice is about single files; a copied folder with only small files is found whole.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(50)]
    public void DUP_10_a_copied_folder_is_found_whole_whatever_the_choice(int mb)
    {
        for (byte i = 1; i <= 12; i++) Pair(Path.Join("Trip", i % 2 == 0 ? "Day 1" : "Day 2", $"photo{i}.jpg"), 30_000 + i, i);
        var found = CleanupMeasurer.FindDuplicates(Places, DuplicateSizes.Bytes(mb), FolderMin);
        Assert.Equal(12, Assert.Single(found.Folders).Files.Count);
        Assert.Empty(found.Files);
    }

    /// <summary>DUP-10: each choice, the page and the "none found" line say the chosen size.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(50)]
    public void DUP_10_the_page_says_the_chosen_size(int mb)
    {
        var t = Texts.English;
        Says(mb, t.DuplicateSizeChoice(mb));
        Says(mb, t.DuplicatesAbout(mb));
        Says(mb, t.NoDuplicatesFrom(mb));
        foreach (var other in new[] { 1, 5, 10, 50 }.Where(o => o != mb))
        {
            Assert.NotEqual(t.DuplicateSizeChoice(other), t.DuplicateSizeChoice(mb));
            Assert.DoesNotMatch(new Regex($@"(?<![\d.,]){other}\s?MB\b"), t.DuplicateSizeChoice(mb));
            Assert.DoesNotMatch(new Regex($@"(?<![\d.,]){other}\s?MB\b"), t.NoDuplicatesFrom(mb));
        }
    }

    /// <summary>DUP-10: the drop-down says what it is for.</summary>
    [Fact]
    public void DUP_10_the_drop_down_has_a_label() => Assert.False(string.IsNullOrWhiteSpace(Texts.English.DuplicateSizeLabel));
}
