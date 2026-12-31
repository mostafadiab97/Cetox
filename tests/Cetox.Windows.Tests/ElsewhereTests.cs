using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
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

    /// <summary>The folder above the place is the link (a moved AppData), so the place itself looks like a plain folder.</summary>
    // Requirement: ACT-07, NEV-06
    [Fact]
    public void A_place_below_a_link_is_not_counted_and_not_planned()
    {
        Directory.CreateDirectory(Path.Join(_root, "real", "sub"));
        File.WriteAllBytes(Path.Join(_root, "real", "sub", "a.tmp"), new byte[100]);
        Directory.CreateSymbolicLink(Path.Join(_root, "link"), Path.Join(_root, "real"));
        var tokens = new Dictionary<string, string> { ["Root"] = _root };
        var linked = new CleanupLocation("t", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{Root}\link\sub"]);
        var plain = linked with { Paths = [@"{Root}\real\sub"] };
        Assert.Empty(PlanBuilder.Files([linked], tokens, DateTimeOffset.Now, elsewhere: FileActions.IsElsewhere));
        Assert.Single(PlanBuilder.Files([plain], tokens, DateTimeOffset.Now, elsewhere: FileActions.IsElsewhere));
        var item = CleanupMeasurer.Measure(linked, tokens, DateTimeOffset.Now, elsewhere: FileActions.IsElsewhere);
        Assert.Equal((0L, 1), (item.Bytes, item.Linked));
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
        // The compare with the copy that stays reads both files: it does not start either.
        var copy = Path.Join(_root, "b.bin");
        File.WriteAllBytes(copy, new byte[100]);
        Assert.Null(new FileActions(new ShellRecycleBin()).SameContent(file, copy, CancellationToken.None));
        Assert.Null(new FileActions(new ShellRecycleBin()).SameContent(copy, file, CancellationToken.None));
        File.SetAttributes(file, FileAttributes.Normal);
        Assert.True(new FileActions(new ShellRecycleBin()).SameContent(file, copy, CancellationToken.None));
    }

    /// <summary>Makes a key nobody may read (its owner may still delete it).</summary>
    private static void Close(string key)
    {
        using var closed = Registry.CurrentUser.CreateSubKey(key + @"\UserSyncRoots");
        var rules = new System.Security.AccessControl.RegistrySecurity();
        rules.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        rules.AddAccessRule(new System.Security.AccessControl.RegistryAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User!,
            System.Security.AccessControl.RegistryRights.Delete | System.Security.AccessControl.RegistryRights.ReadPermissions, System.Security.AccessControl.AccessControlType.Allow));
        closed.SetAccessControl(rules);
    }

    /// <summary>Opens it again, so that the test can remove what it made.</summary>
    private static void Reopen(string key)
    {
        using var closed = Registry.CurrentUser.OpenSubKey(key + @"\UserSyncRoots", RegistryKeyPermissionCheck.ReadWriteSubTree, System.Security.AccessControl.RegistryRights.ChangePermissions);
        var rules = new System.Security.AccessControl.RegistrySecurity();
        rules.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
        closed?.SetAccessControl(rules);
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
            var (folders, allRead) = Protection.SyncFolders(key, Registry.CurrentUser);
            Assert.Equal([@"D:\Alex\iCloud Photos"], folders);
            Assert.True(allRead);
            Assert.Empty(Protection.SyncFolders(key + @"\none", Registry.CurrentUser).Folders);
            Close(key + @"\Closed");
            (folders, allRead) = Protection.SyncFolders(key, Registry.CurrentUser);
            Assert.False(allRead); // a doubt: the guard then protects the user's own folders
            Assert.Single(folders); // and the readable entry still counts
        }
        finally
        {
            Reopen(key + @"\Closed");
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
