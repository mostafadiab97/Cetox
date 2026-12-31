using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>One walk for all readers of the user's folders (second review F P-05): the same results as one walk each.</summary>
public sealed class SharedWalkTests : IDisposable
{
    private readonly string _root = Directory.CreateDirectory(Path.Join(Path.GetTempPath(), "cetox-walk-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow.AddDays(400); // the files made now are old then

    public void Dispose() => Directory.Delete(_root, true);

    private string Make(string relative, int bytes, byte fill = 1)
    {
        var path = Path.Join(_root, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = new byte[bytes];
        Array.Fill(data, fill);
        File.WriteAllBytes(path, data);
        return path;
    }

    [Fact]
    public void Every_reader_finds_the_same_as_with_a_walk_of_its_own_and_each_folder_is_walked_once()
    {
        Make("Documents/a.bin", 5000);
        Make("Documents/Trip/1.jpg", 3000, 2);
        Make("Documents/Trip/2.jpg", 3000, 3);
        Make("Downloads/a copy.bin", 5000);
        Make("Downloads/Trip/1.jpg", 3000, 2);
        Make("Downloads/Trip/2.jpg", 3000, 3);
        Make("Downloads2/not mine.bin", 7000);
        var documents = Path.Join(_root, "Documents");
        var downloads = Path.Join(_root, "Downloads");
        string[] roots = [documents, downloads];
        var walk = new SharedWalk(roots);

        Assert.Equal(CleanupMeasurer.BigOldFiles(roots, 4000, TimeSpan.FromDays(180), Now),
            CleanupMeasurer.BigOldFiles(roots, 4000, TimeSpan.FromDays(180), Now, shared: walk));
        var alone = CleanupMeasurer.FindDuplicates(roots, 1000, 1000);
        var shared = CleanupMeasurer.FindDuplicates(roots, 1000, 1000, shared: walk);
        Assert.Equal(Paths(alone), Paths(shared));
        Assert.NotEmpty(shared.Folders);
        Assert.Equal(3, walk.Under(downloads).Count());
        Assert.Equal(2, walk.Under(Path.Join(downloads, "Trip")).Count()); // a folder inside a shared one
        Assert.Equal(2, walk.Walks);

        Assert.Equal("not mine.bin", Path.GetFileName(Assert.Single(walk.Under(Path.Join(_root, "Downloads2"))).Path)); // not mixed up with Downloads
        Assert.Equal(3, walk.Walks);

        static List<string> Paths(DuplicateFind d) => d.Files.SelectMany(s => s.Paths).Concat(d.Folders.SelectMany(f => f.Folders)).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>Review 0.15, M1: a OneDrive folder moved to another drive is a link, with Documents inside it.</summary>
    [Fact]
    public void A_root_that_is_a_link_does_not_hide_the_folders_inside_it()
    {
        Make("Moved/Documents/a.bin", 5000);
        var link = Path.Join(_root, "OneDrive");
        try { Directory.CreateSymbolicLink(link, Path.Join(_root, "Moved")); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; } // not allowed for this account
        var documents = Path.Join(link, "Documents");
        var walk = new SharedWalk([documents, link]);
        Assert.Single(CleanupMeasurer.BigOldFiles([documents], 1000, TimeSpan.FromDays(180), Now, shared: walk));
        Assert.Empty(walk.Under(link)); // the link itself is not followed, as before
    }

    [Fact]
    public void A_folder_not_old_enough_or_not_there_gives_nothing_and_Stop_keeps_no_half_list()
    {
        var folder = Path.GetDirectoryName(Make("Downloads/new.bin", 5000))!;
        var walk = new SharedWalk([folder]);
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        Assert.Throws<OperationCanceledException>(() => walk.Under(folder, stop.Token).ToList());
        Assert.Equal(0, walk.Walks);
        Assert.Empty(CleanupMeasurer.BigOldFiles([folder], 1, TimeSpan.FromDays(180), DateTimeOffset.UtcNow, shared: walk));
        Assert.Single(walk.Under(folder));
        Assert.Empty(walk.Under(Path.Join(_root, "gone")));
    }
}
