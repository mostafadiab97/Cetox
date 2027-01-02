using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>DUP-11: ticking every copy of the same content in a list of single files is found before anything goes.
/// Written from the requirement, before the code (D-079).</summary>
public sealed class LastCopyRequirementTests : IDisposable
{
    private const long Size = 50L << 20;
    private const string Downloads = @"C:\Users\Alex\Downloads";
    private const string A = Downloads + @"\holiday.mp4", B = Downloads + @"\holiday (1).mp4", C = Downloads + @"\Trip\film.mp4", D = Downloads + @"\Trip\film (1).mp4";
    private const string Elsewhere = @"D:\Archive\holiday.mp4";
    private static readonly DateTime Old = new(2025, 3, 4, 5, 6, 7, DateTimeKind.Utc);

    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-last-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly Dictionary<string, (string Head, string Tail)> _content = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _reads = [];

    public LastCopyRequirementTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>An invented disk: the tail of a file is its last byte; a file without content here cannot be read.</summary>
    private LastCopies Invented() => new((path, atMost, _) =>
    {
        _reads.Add(path);
        return _content.TryGetValue(path, out var c) ? (atMost >= Size ? $"{c.Head}|{c.Tail}" : c.Head) : null;
    });

    private void Same(params string[] paths)
    {
        foreach (var path in paths) _content[path] = ("film", "end");
    }

    private static PlannedFile Ticked(string path, string? place = null, long size = Size) =>
        new(path, size, Old, place ?? CleanupCatalog.OldDownloads, Downloads, UserChose: true);

    private static void Groups(IReadOnlyList<IReadOnlyList<PlannedFile>> found, params string[][] expected)
    {
        static string[] Lines(IEnumerable<IEnumerable<string>> groups) =>
            [.. groups.Select(g => string.Join(" + ", g.Order(StringComparer.Ordinal))).Order(StringComparer.Ordinal)];
        Assert.Equal(Lines(expected), Lines(found.Select(g => g.Select(f => f.Path))));
    }

    // Requirement: DUP-11, NEV-02
    [Fact]
    public void Every_copy_ticked_is_found()
    {
        Same(A, B);
        Groups(Invented().Find([Ticked(A), Ticked(B)], [], default), [A, B]);
    }

    // Requirement: DUP-11, NEV-02
    [Fact]
    public void One_copy_ticked_in_each_of_the_two_lists_is_found()
    {
        Same(A, B);
        PlannedFile[] planned = [Ticked(A), Ticked(B, CleanupCatalog.BigOldFiles)];
        Groups(LastCopies.MayBe(planned), [A, B]);
        Groups(Invented().Find(planned, [], default), [A, B]);
    }

    // Requirement: DUP-11
    [Fact]
    public void Two_contents_of_the_same_size_are_two_groups()
    {
        Same(A, B);
        _content[C] = _content[D] = ("other", "end");
        Groups(Invented().Find([Ticked(A), Ticked(C), Ticked(B), Ticked(D)], [], default), [A, B], [C, D]);
    }

    // Requirement: DUP-11
    [Fact]
    public void A_known_copy_that_is_not_ticked_stays_so_there_is_no_warning_until_it_is_ticked_too()
    {
        Same(A, B, C);
        var copies = Invented();
        (string, long)[] known = [(A, Size), (B, Size), (C, Size)];
        Groups(copies.Find([Ticked(A), Ticked(B)], known, default));
        Groups(copies.Find([Ticked(A), Ticked(B), Ticked(C)], known, default), [A, B, C]);
    }

    // Requirement: DUP-11, NEV-02
    [Fact]
    public void The_ticked_files_themselves_in_other_letter_case_are_no_copy_that_stays()
    {
        Same(A, B);
        Groups(Invented().Find([Ticked(A), Ticked(B)], [(A.ToUpperInvariant(), Size), (B.ToLowerInvariant(), Size)], default), [A, B]);
    }

    // Requirement: DUP-11, NEV-02
    [Fact]
    public void A_known_file_that_differs_only_at_its_end_is_no_copy_that_stays()
    {
        Same(A, B);
        _content[Elsewhere] = ("film", "other end");
        Groups(Invented().Find([Ticked(A), Ticked(B)], [(Elsewhere, Size)], default), [A, B]);
    }

    // Requirement: DUP-11, NEV-02, NEV-06
    [Fact]
    public void A_known_file_that_cannot_be_compared_does_not_silence_the_warning()
    {
        Same(A, B);
        Groups(Invented().Find([Ticked(A), Ticked(B)], [(Elsewhere, Size)], default), [A, B]);
    }

    // Requirement: DUP-11, DUP-05
    [Fact]
    public void The_copy_that_a_planned_duplicate_keeps_stays()
    {
        Same(A, B, C, Elsewhere);
        var duplicate = Ticked(C, CleanupCatalog.Duplicates) with { KeepCopy = Elsewhere };
        Groups(Invented().Find([Ticked(A), Ticked(B), duplicate], [(C, Size)], default));
    }

    // Requirement: DUP-11, NEV-02
    [Fact]
    public void The_kept_copy_of_another_content_does_not_silence_the_warning()
    {
        Same(A, B);
        _content[C] = _content[Elsewhere] = ("other", "end");
        var duplicate = Ticked(C, CleanupCatalog.Duplicates) with { KeepCopy = Elsewhere };
        Groups(Invented().Find([Ticked(A), Ticked(B), duplicate], [(C, Size), (Elsewhere, Size)], default), [A, B]);
    }

    public static TheoryData<string> OtherPlaces => [CleanupCatalog.Duplicates, CleanupCatalog.Leftovers, "user-temp"];

    // Requirement: DUP-11, NEV-02
    [Theory]
    [MemberData(nameof(OtherPlaces))]
    public void A_copy_that_goes_from_another_place_is_no_copy_that_stays(string place)
    {
        Same(A, B, C);
        Groups(Invented().Find([Ticked(A), Ticked(B), Ticked(C, place)], [(C, Size)], default), [A, B]);
    }

    // Requirement: DUP-11
    [Theory]
    [MemberData(nameof(OtherPlaces))]
    public void Only_files_of_the_two_lists_of_single_files_count_as_ticked(string place)
    {
        Same(A, B, C);
        PlannedFile[] planned = [Ticked(A), Ticked(B, place), Ticked(C, place)];
        Groups(LastCopies.MayBe(planned));
        Groups(Invented().Find(planned, [], default));
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void One_file_ticked_in_both_lists_is_not_two_copies()
    {
        Same(A);
        PlannedFile[] planned = [Ticked(A), Ticked(A.ToUpperInvariant(), CleanupCatalog.BigOldFiles)];
        Groups(LastCopies.MayBe(planned));
        Groups(Invented().Find(planned, [], default));
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void Same_first_bytes_but_another_end_is_never_called_the_same()
    {
        Same(A, B);
        _content[C] = ("film", "other end");
        Groups(Invented().Find([Ticked(A), Ticked(C)], [], default));
        Groups(Invented().Find([Ticked(A), Ticked(B), Ticked(C)], [], default), [A, B]);
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void Files_that_cannot_be_compared_are_never_called_the_same()
    {
        Same(A, B);
        Groups(Invented().Find([Ticked(C), Ticked(D)], [], default));
        Groups(Invented().Find([Ticked(A), Ticked(C)], [], default));
        Groups(Invented().Find([Ticked(A), Ticked(C), Ticked(B), Ticked(D)], [], default), [A, B]);
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void A_file_whose_end_cannot_be_read_is_never_called_the_same()
    {
        var copies = new LastCopies((_, atMost, _) => atMost >= Size ? null : "film");
        Groups(copies.Find([Ticked(A), Ticked(B)], [], default));
    }

    // Requirement: DUP-11
    [Fact]
    public void Files_of_other_sizes_are_never_read()
    {
        Same(A, B, C, Elsewhere);
        Groups(Invented().Find([Ticked(A), Ticked(B), Ticked(C, size: Size + 1)], [(Elsewhere, Size - 1)], default), [A, B]);
        Assert.DoesNotContain(C, _reads, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(Elsewhere, _reads, StringComparer.OrdinalIgnoreCase);
    }

    // Requirement: DUP-11
    [Fact]
    public void Asked_again_it_gives_the_same_answer_without_reading_again()
    {
        Same(A, B);
        _content[Elsewhere] = ("film", "other end");
        var copies = Invented();
        PlannedFile[] planned = [Ticked(A), Ticked(B)];
        Groups(copies.Find(planned, [(Elsewhere, Size)], default), [A, B]);
        var reads = _reads.Count;
        Groups(copies.Find(planned, [(Elsewhere, Size)], default), [A, B]);
        Assert.Equal(reads, _reads.Count);
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void A_file_changed_since_the_last_answer_is_compared_anew()
    {
        Same(A, B);
        var copies = Invented();
        Groups(copies.Find([Ticked(A), Ticked(B)], [], default), [A, B]);
        _content[B] = ("film", "new end");
        Groups(copies.Find([Ticked(A), Ticked(B) with { ChangedUtc = Old.AddDays(1) }], [], default));
    }

    // Requirement: DUP-11
    [Fact]
    public void Cancelling_stops_the_comparing_and_the_next_answer_is_whole()
    {
        var planned = Enumerable.Range(0, 20).Select(i => Ticked($@"{Downloads}\clip{i}.mp4")).ToArray();
        Same([.. planned.Select(p => p.Path)]);
        using var stop = new CancellationTokenSource();
        var reads = 0;
        var copies = new LastCopies((_, _, _) =>
        {
            if (++reads == 3) stop.Cancel();
            return "film";
        });
        Assert.ThrowsAny<OperationCanceledException>(() => copies.Find(planned, [], stop.Token));
        Assert.Equal(3, reads);
        Groups(copies.Find(planned, [], default), [.. planned.Select(p => p.Path)]);
    }

    // Requirement: DUP-11
    [Fact]
    public void MayBe_groups_by_size_at_once_without_reading()
    {
        Groups(LastCopies.MayBe([Ticked(A), Ticked(C, size: 7), Ticked(B), Ticked(D, size: 7), Ticked(Elsewhere, size: 8)]), [A, B], [C, D]);
    }

    // Requirement: DUP-11
    [Fact]
    public void Empty_files_are_no_copies_of_each_other()
    {
        Same(A, B);
        PlannedFile[] planned = [Ticked(A, size: 0), Ticked(B, size: 0)];
        Groups(LastCopies.MayBe(planned));
        Groups(Invented().Find(planned, [], default));
    }

    private PlannedFile OnDisk(string name, int size = 3_000_000, int otherByteAt = -1)
    {
        var path = Path.Join(_root, name);
        var data = new byte[size];
        new Random(11).NextBytes(data);
        if (otherByteAt >= 0) data[otherByteAt] ^= 1;
        File.WriteAllBytes(path, data);
        return Ticked(path, size: size) with { ChangedUtc = File.GetLastWriteTimeUtc(path) };
    }

    // Requirement: DUP-11, NEV-02
    [Theory]
    [InlineData(1)]
    [InlineData(5_000)]
    [InlineData(3_000_000)]
    public void Files_on_disk_with_the_same_content_are_found_and_a_copy_that_stays_is_seen(int size)
    {
        var (one, two, kept) = (OnDisk("one.bin", size), OnDisk("two.bin", size), OnDisk("kept.bin", size));
        Groups(new LastCopies().Find([one, two], [], default), [one.Path, two.Path]);
        Groups(new LastCopies().Find([one, two], [(kept.Path, size)], default));
    }

    // Requirement: DUP-11, NEV-06
    [Theory]
    [InlineData(0)]
    [InlineData(1_500_000)]
    [InlineData(2_999_999)]
    public void Files_on_disk_that_differ_in_one_byte_are_not_the_same(int at)
    {
        var (one, two, other) = (OnDisk("one.bin"), OnDisk("two.bin"), OnDisk("other.bin", otherByteAt: at));
        Groups(new LastCopies().Find([one, two, other], [], default), [one.Path, two.Path]);
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void Missing_and_locked_files_on_disk_are_left_out_without_an_error()
    {
        var (one, two, locked, gone) = (OnDisk("one.bin"), OnDisk("two.bin"), OnDisk("locked.bin"), OnDisk("gone.bin"));
        File.Delete(gone.Path);
        using var hold = new FileStream(locked.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Groups(new LastCopies().Find([gone, one, locked, two], [], default), [one.Path, two.Path]);
    }

    // Requirement: DUP-11
    [Fact]
    public void The_warning_names_the_files_and_says_that_no_copy_stays_that_Cetox_knows_of()
    {
        var text = Texts.English.NoCopyStays("holiday.mp4, film.mp4");
        Assert.Contains("holiday.mp4, film.mp4", text, StringComparison.Ordinal);
        Assert.Matches(@"(?i)\bno (other )?copy\b.*\bstays\b", text);
        Assert.Contains("Cetox knows", text, StringComparison.Ordinal);
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void While_it_compares_it_says_so_and_does_not_claim_they_are_the_same()
    {
        var text = Texts.English.NoCopyMayStay("holiday.mp4, film.mp4");
        Assert.Contains("holiday.mp4, film.mp4", text, StringComparison.Ordinal);
        Assert.Matches(@"(?i)\bcompar(es|ing)\b", text);
        Assert.Matches(@"(?i)\b(may|might|could|if|whether)\b", text);
        Assert.DoesNotMatch(@"(?i)\b(these|the|both|all)( \w+)? files are (the same|identical)\b", text);
    }

    // Requirement: DUP-11, NEV-06
    [Fact]
    public void Only_Duplicate_files_promises_that_one_copy_stays()
    {
        Assert.Contains("Duplicate files", Texts.English.DuplicatesNote, StringComparison.Ordinal);
        Assert.Matches(@"(?i)\bone copy\b", Texts.English.DuplicatesNote);
        Assert.DoesNotMatch(@"(?i)\b(one|a|last) copy\b|\bcopy (always )?(stays|remains|is kept)\b", Texts.English.YourFilesNote);
    }
}
