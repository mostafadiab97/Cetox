using Cetox.Core.Actions;
using Cetox.Windows;
using Microsoft.Win32;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Folders and files that are not where they seem (review D-15, D-17, R-09).</summary>
public sealed class ElsewhereTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-elsewhere-").FullName;

    public void Dispose()
    {
        // The junction first and alone: deleting it removes the link, never what it points to.
        var link = Path.Join(_root, "link");
        if (Directory.Exists(link)) Directory.Delete(link);
        Directory.Delete(_root, true);
    }

    // Requirement: ACT-07
    [Fact]
    public void A_folder_behind_a_junction_is_elsewhere_and_a_plain_one_is_not()
    {
        var real = Directory.CreateDirectory(Path.Join(_root, "real", "sub")).FullName;
        Directory.CreateSymbolicLink(Path.Join(_root, "link"), Path.Join(_root, "real"));
        Assert.False(FileActions.IsElsewhere(real));
        Assert.True(FileActions.IsElsewhere(Path.Join(_root, "link", "sub")));
        Assert.True(FileActions.IsElsewhere(Path.Join(_root, "link")));
        Assert.False(FileActions.IsElsewhere(Path.Join(_root, "nothing here")));
        Assert.False(FileActions.IsElsewhere(Path.GetTempPath().TrimEnd('\\'))); // also when Windows gives it with short names
    }

    // Requirement: ACT-03
    [Fact]
    public void A_file_that_became_online_only_after_the_review_is_left_alone()
    {
        var file = Path.Join(_root, "a.bin");
        File.WriteAllBytes(file, new byte[100]);
        var changed = FileActions.Changed(File.GetLastWriteTimeUtc(file), File.GetCreationTimeUtc(file));
        using (var open = FileActions.Open(file, 100, changed, false, out _, out _)) Assert.NotNull(open);
        File.SetAttributes(file, FileAttributes.Offline);
        using (var open = FileActions.Open(file, 100, changed, false, out var fail, out _))
        {
            Assert.Null(open);
            Assert.Equal((ActKind.Gone, Reasons.OnlineOnly), (fail.Kind, fail.Reason));
        }
        File.SetAttributes(file, FileAttributes.Normal);
    }

    // Requirement: DUP-06
    [Fact]
    public void Folders_of_other_cloud_programs_are_read_from_Windows()
    {
        var key = @"Software\CetoxTest\" + Guid.NewGuid().ToString("N");
        try
        {
            using (var roots = Registry.CurrentUser.CreateSubKey(key + @"\iCloudPhotos!S-1-5-21-1!Personal\UserSyncRoots"))
                roots.SetValue("S-1-5-21-1", @"D:\Alex\iCloud Photos\");
            Registry.CurrentUser.CreateSubKey(key + @"\Broken").Dispose();
            Assert.Equal([@"D:\Alex\iCloud Photos"], Protection.SyncFolders(key, Registry.CurrentUser));
            Assert.Empty(Protection.SyncFolders(key + @"\none", Registry.CurrentUser));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(key, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void Downloads_is_read_from_Windows()
    {
        Assert.True(Path.IsPathFullyQualified(Protection.Downloads()));
        Assert.Equal(Protection.Downloads(), CleanupProbe.Tokens()["Downloads"]);
    }
}
