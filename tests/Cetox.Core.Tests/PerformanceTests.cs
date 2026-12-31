using System.Diagnostics;
using Cetox.Core.Space;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.Core.Tests;

/// <summary>
/// Speed of the space scan on a generated tree (50,000 files in 2,500 folders). Runs alone in its own CI step
/// (speed tests must not run side by side, L-07); the limit is far above the normal time so it only catches a real
/// slowdown (a quadratic step, say), not a busy runner. Real-drive numbers come from the CI scan of C:\ and the test PC.
/// </summary>
[Trait("Category", "Performance")]
public sealed class PerformanceTests(ITestOutputHelper output) : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-perf-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Scans_50000_files_quickly()
    {
        const int folders = 2500, filesPerFolder = 20;
        var make = Stopwatch.StartNew();
        for (var d = 0; d < folders; d++)
        {
            var dir = Path.Join(_root, $"g{d % 50}", $"f{d}");
            Directory.CreateDirectory(dir);
            for (var f = 0; f < filesPerFolder; f++) File.WriteAllBytes(Path.Join(dir, $"{f}.bin"), new byte[(f + 1) * 10]);
        }
        output.WriteLine($"generated {folders * filesPerFolder:N0} files in {make.Elapsed.TotalSeconds:0.0} s");

        var scan = Stopwatch.StartNew();
        var r = SpaceScanner.Scan(_root);
        scan.Stop();
        output.WriteLine($"PERF scan of {r.Root.FileCount:N0} files in {r.Root.FolderCount:N0} folders: {scan.Elapsed.TotalSeconds:0.00} s");

        Assert.Equal(folders * filesPerFolder, r.Root.FileCount);
        Assert.True(scan.Elapsed < TimeSpan.FromSeconds(60), $"scan took {scan.Elapsed.TotalSeconds:0.0} s");
        output.WriteLine($"PERF peak memory {Process.GetCurrentProcess().PeakWorkingSet64 >> 20} MB");
    }

    /// <summary>Review T-02: the duplicate search over 20,000 files, with a folder of 5,000 files copied twice and 200
    /// pairs of single files.</summary>
    [Fact]
    public void Finds_duplicates_and_copied_folders_quickly()
    {
        var random = new Random(11);
        void Write(string relative, byte[] data)
        {
            var path = Path.Join(_root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data);
        }
        byte[] Bytes(int n) { var b = new byte[n]; random.NextBytes(b); return b; }
        for (var i = 0; i < 9_600; i++) Write(Path.Join("other", $"{i % 100}", $"{i}.bin"), Bytes(500 + i % 3000));
        for (var i = 0; i < 5_000; i++)
        {
            var data = Bytes(2_000);
            foreach (var copy in new[] { "one", "two" }) Write(Path.Join(copy, "Album", $"{i % 50}", $"{i}.bin"), data);
        }
        for (var i = 0; i < 200; i++)
        {
            var data = Bytes(100_000 + i);
            Write(Path.Join("other", "a", $"{i}.dat"), data);
            Write(Path.Join("other", "b", $"copy {i}.dat"), data);
        }
        var watch = Stopwatch.StartNew();
        var found = Cetox.Core.Cleanup.CleanupMeasurer.FindDuplicates([_root], 100_000, 1_000_000);
        output.WriteLine($"PERF duplicate search of 20,000 files: {watch.Elapsed.TotalSeconds:0.00} s; peak memory {Process.GetCurrentProcess().PeakWorkingSet64 >> 20} MB");
        Assert.Equal(200, found.Files.Count);
        Assert.Equal(5_000, Assert.Single(found.Folders).Files.Count);
        Assert.False(found.LimitReached);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(60), $"the search took {watch.Elapsed.TotalSeconds:0.0} s");
    }

    /// <summary>Review P-02: the search says so when it stops at its reading limit.</summary>
    // Requirement: DUP-07
    [Fact]
    public void A_search_cut_off_at_the_reading_limit_says_so()
    {
        foreach (var name in new[] { "a", "b", "c", "d" }) File.WriteAllBytes(Path.Join(_root, name), new byte[200_000]);
        Assert.True(Cetox.Core.Cleanup.CleanupMeasurer.FindDuplicates([_root], 100_000, long.MaxValue, readAtMost: 100_000).LimitReached);
        Assert.False(Cetox.Core.Cleanup.CleanupMeasurer.FindDuplicates([_root], 100_000, long.MaxValue).LimitReached);
    }
}
