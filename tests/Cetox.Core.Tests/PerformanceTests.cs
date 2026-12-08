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
    }
}
