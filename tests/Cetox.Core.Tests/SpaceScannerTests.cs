using Cetox.Core.Reports;
using Cetox.Core.Space;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class SpaceScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-test-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Make(string relative, int bytes)
    {
        var path = Path.Join(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        return path;
    }

    [Fact]
    public void Adds_up_sizes_counts_and_sorts_biggest_first()
    {
        Make("a/b/big.bin", 5000);
        Make("a/x.bin", 1000);
        Make("c/y.bin", 300);
        Make("top.bin", 10);
        Directory.CreateDirectory(Path.Join(_root, "empty"));

        var r = SpaceScanner.Scan(_root);

        Assert.Equal(6310, r.Root.Size);
        Assert.Equal(4, r.Root.FileCount);
        Assert.Equal(4, r.Root.FolderCount); // a, a/b, c, empty
        Assert.Equal(10, r.Root.OwnFilesSize);
        Assert.Equal(["a", "c", "empty"], r.Root.Children.Select(c => c.Name));
        Assert.Equal(6000, r.Root.Children[0].Size);
        Assert.Equal(6000.0 / 6310, r.Root.Children[0].ShareOfParent, 6);
        Assert.Equal(["big.bin", "x.bin", "y.bin", "top.bin"], r.BiggestFiles.Select(f => f.Name));
        Assert.Equal(0, r.UnreadableFolders);
        Assert.False(r.Cancelled);
        Assert.False(r.Root.Incomplete);
    }

    [Fact]
    public void Keeps_only_the_biggest_files()
    {
        for (var i = 1; i <= SpaceScanner.BiggestFilesKept + 20; i++) Make($"f/{i}.bin", i);
        var r = SpaceScanner.Scan(_root);
        Assert.Equal(SpaceScanner.BiggestFilesKept, r.BiggestFiles.Count);
        Assert.Equal(SpaceScanner.BiggestFilesKept + 20, r.BiggestFiles[0].Size);
        Assert.Equal(21, r.BiggestFiles[^1].Size);
    }

    [Fact]
    public void Does_not_follow_links_so_nothing_is_counted_twice()
    {
        Make("real/data.bin", 2000);
        try
        {
            Directory.CreateSymbolicLink(Path.Join(_root, "loop"), _root);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return; // Windows without developer mode or admin cannot create links; the rule is still covered on Linux.
        }
        var r = SpaceScanner.Scan(_root);
        Assert.Equal(2000, r.Root.Size);
        Assert.True(r.Root.Children.Single(c => c.Name == "loop").IsLink);
    }

    [Fact]
    public void Plain_files_and_folders_are_not_links_but_symbolic_links_are()
    {
        Make("plain/file.bin", 10);
        Assert.False(SpaceScanner.IsLink(Path.Join(_root, "plain"), isDirectory: true));
        Assert.False(SpaceScanner.IsLink(Path.Join(_root, "plain", "file.bin"), isDirectory: false));
        try
        {
            File.CreateSymbolicLink(Path.Join(_root, "filelink"), Path.Join(_root, "plain", "file.bin"));
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return;
        }
        Assert.True(SpaceScanner.IsLink(Path.Join(_root, "filelink"), isDirectory: false));
    }

    [Fact]
    public void A_cancelled_scan_says_so_and_marks_the_tree_incomplete()
    {
        Make("a/1.bin", 10);
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        var r = SpaceScanner.Scan(_root, cancel: cancel.Token);
        Assert.True(r.Cancelled);
        Assert.True(r.Root.Incomplete);
    }

    [Fact]
    public void Report_includes_the_scan_with_the_user_folder_hidden()
    {
        Make("big/movie.bin", 4096);
        var r = SpaceScanner.Scan(_root);
        var input = new ReportInput("0.1.0", DateTimeOffset.Now, new WindowsFacts(null, null, null, null), [], r, null, null, _root);
        var text = HealthReport.Build(Texts.English, input);
        Assert.Contains("Space scan of %USERPROFILE%: 4.0 KB", text);
        Assert.Contains(@"%USERPROFILE%" + Path.DirectorySeparatorChar + "big", text);
        Assert.DoesNotContain(_root, text);
    }
}
