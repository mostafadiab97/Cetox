using Cetox.Core.Cleanup;
using Cetox.Tests;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Helper review of 0.17.0, part 2: what needs real Windows files. Each seen failing before the fix.</summary>
public sealed class ReviewFaultTests : IDisposable
{
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-review-" + Guid.NewGuid().ToString("N")[..8]);

    public ReviewFaultTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private string Make(string name, int bytes = 2000)
    {
        var path = Path.Join(_root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, Enumerable.Range(0, bytes).Select(i => (byte)(i * 7)).ToArray());
        return path;
    }

    /// <summary>3: a closed folder in Documents or Downloads is counted for everything that reads them.</summary>
    // Requirement: LOK-05
    [Fact]
    public void A_closed_folder_in_the_users_folders_is_counted()
    {
        Make(@"Documents\a.bin");
        Make(@"Documents\closed\b.bin");
        Make(@"Downloads\c.bin");
        using var locked = new LockedFolder(Path.Join(_root, @"Documents\closed"));
        var walk = new SharedWalk([Path.Join(_root, "Documents"), Path.Join(_root, "Downloads")]);
        foreach (var d in new[] { "Documents", "Downloads" }) _ = walk.Under(Path.Join(_root, d)).ToList();
        Assert.Equal(1, walk.NotRead([Path.Join(_root, "Documents"), Path.Join(_root, "Downloads")]));
        Assert.Equal(0, walk.NotRead([Path.Join(_root, "Downloads")]));
    }

    /// <summary>12: two folders are not called the same when one holds something Cetox could not look at.</summary>
    // Requirement: DUP-04, NEV-06
    [Fact]
    public void A_folder_with_a_closed_folder_inside_is_no_copy()
    {
        foreach (var d in new[] { "one", "two" }) { Make($@"{d}\a.bin"); Make($@"{d}\b.bin", 3000); }
        Assert.Single(CleanupMeasurer.FindDuplicates([_root], 1, 1).Folders);
        Make(@"two\closed\own.txt");
        using var locked = new LockedFolder(Path.Join(_root, @"two\closed"));
        Assert.Empty(CleanupMeasurer.FindDuplicates([_root], 1, 1).Folders);
        Assert.Empty(CleanupMeasurer.FindDuplicates([_root], 1, 1, shared: new SharedWalk([_root])).Folders);
    }

    /// <summary>7: a place of Windows whose content only an administrator may see is "not readable", never empty.</summary>
    // Requirement: LOK-05, LOK-06
    [Fact]
    public void An_administrators_place_with_only_closed_folders_is_not_readable()
    {
        Make(@"place\closed\a.bin");
        using var locked = new LockedFolder(Path.Join(_root, @"place\closed"));
        var place = new CleanupLocation("windows-temp", CleanupGroup.Windows, CleanupRisk.AdminOnly, [@"{Windows}\place"]);
        Assert.True(CleanupMeasurer.Measure(place, new Dictionary<string, string> { ["Windows"] = _root }, DateTimeOffset.Now).NotReadable);
    }

    /// <summary>6: the check at sign-in found the damaged file first: the next window still says so, once.</summary>
    // Requirement: NEV-06
    [Fact]
    public void A_damaged_settings_file_is_still_said_by_the_next_window()
    {
        File.WriteAllText(Path.Join(_root, "settings.json"), "{ not json");
        _ = new SettingsStore(_root).Load(); // another start, without a window
        var window = new SettingsStore(_root);
        _ = window.Load();
        Assert.True(window.PutAside);
        window.PutAside = false; // said
        Assert.False(new SettingsStore(_root).PutAside);
    }

    /// <summary>11: old files in a folder Cetox never touches are not offered, and that is said instead of an empty row.</summary>
    // Requirement: LOK-06, CHK-03
    [Fact]
    public void Old_downloads_in_a_cloud_folder_are_counted_as_left_alone()
    {
        var old = Make(@"Downloads\a.bin");
        File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-400));
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-400));
        var place = CleanupCatalog.All.Single(l => l.Id == CleanupCatalog.OldDownloads);
        var tokens = new Dictionary<string, string> { ["Downloads"] = Path.Join(_root, "Downloads") };
        var guard = new Cetox.Core.Actions.SafetyGuard([_root], []);
        var found = YourFilesPlanner.OldDownloads(place, tokens, DateTimeOffset.Now, guard, default, new SharedWalk([Path.Join(_root, "Downloads")]), out var leftAlone);
        Assert.Empty(found);
        Assert.Equal(1, leftAlone);
    }

    // Requirement: ACT-08
    [Theory]
    [InlineData("ends with a dot.")]
    [InlineData("ends with a space ")]
    public void A_name_Windows_cannot_handle_is_left_out_and_counted(string name)
    {
        var old = DateTime.UtcNow.AddDays(-5);
        var good = Path.Combine(_root, "good.tmp");
        var bad = Exact(Path.Combine(_root, name));
        foreach (var f in new[] { good, bad }) { File.WriteAllText(f, "x"); File.SetCreationTimeUtc(f, old); File.SetLastWriteTimeUtc(f, old); }
        try
        {
            var place = new CleanupLocation("t", CleanupGroup.Temporary, CleanupRisk.Safe, ["{Temp}"], OlderThan: TimeSpan.FromDays(1));
            var tokens = new Dictionary<string, string> { ["Temp"] = _root };
            Assert.Equal([good], Cetox.Core.Actions.PlanBuilder.Files([place], tokens, DateTimeOffset.Now).Select(f => f.Path));
            var measured = CleanupMeasurer.Measure(place, tokens, DateTimeOffset.Now);
            Assert.Equal(1, measured.Files); // what the look counts is what the review lists
            Assert.Equal(1, measured.NamesLeftOut);
        }
        finally { File.Delete(bad); }
    }

    /// <summary>A path Windows takes letter by letter (it cuts a dot or a space at the end of a name otherwise).</summary>
    private static string Exact(string path) => OperatingSystem.IsWindows() ? @"\\?\" + path : path;
}
