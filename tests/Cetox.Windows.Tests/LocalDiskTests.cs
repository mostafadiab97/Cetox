using System.Runtime.InteropServices;
using Cetox.Windows;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Review R-05: folders on a network or substituted drive are not this PC's disk, so they are not walked.</summary>
public sealed class LocalDiskTests
{
    [Fact]
    public void A_folder_on_the_system_disk_is_local_and_a_share_is_not()
    {
        Assert.True(LocalDisk.Holds(Path.GetTempPath()));
        Assert.False(LocalDisk.Holds(@"\\server\share\Documents"));
    }

    [Fact]
    public void A_substituted_drive_is_not_local()
    {
        var target = Directory.CreateTempSubdirectory("cetox-subst-").FullName;
        var used = DriveInfo.GetDrives().Select(d => char.ToUpperInvariant(d.Name[0])).ToHashSet();
        var letter = "PQRSTUVWXYZ".First(c => !used.Contains(c));
        var drive = $"{letter}:";
        Assert.True(DefineDosDeviceW(0, drive, target), "could not make the test drive");
        try
        {
            Assert.True(LocalDisk.Substituted(drive));
            Assert.False(LocalDisk.Holds(drive + @"\Documents"));
        }
        finally
        {
            Assert.True(DefineDosDeviceW(RemoveDefinition | ExactMatchOnRemove, drive, target), "the test drive was not removed");
            Directory.Delete(target);
        }
    }

    private const uint RemoveDefinition = 0x2, ExactMatchOnRemove = 0x4;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool DefineDosDeviceW(uint flags, string deviceName, string? targetPath);
}

/// <summary>Review D-08: a portable program in the user's Programs folder counts as still there.</summary>
public sealed class ProgramsStillThereTests
{
    [Fact]
    public void A_folder_in_the_users_Programs_folder_is_a_program_still_there()
    {
        var name = "CetoxPortableTest" + Guid.NewGuid().ToString("N")[..6];
        var folder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", name);
        Directory.CreateDirectory(folder);
        try
        {
            Assert.Contains(name, CleanupProbe.ProgramsStillThere());
            Assert.DoesNotContain(name, CleanupProbe.InstalledNames()); // Program Files leftovers keep their own rule
        }
        finally
        {
            Directory.Delete(folder);
        }
    }
}

/// <summary>Inbox 61: recycling "page.htm" never takes the folder "page_files" along (Windows' connected files).</summary>
public sealed class RecycleOnlyTheListedFileTests
{
    [Fact]
    public void Recycling_a_web_page_leaves_its_files_folder()
    {
        var root = Directory.CreateTempSubdirectory("cetox-connected-").FullName;
        try
        {
            var page = Path.Join(root, "a.htm");
            File.WriteAllText(page, "<html><img src=\"a_files/b.png\"></html>");
            Directory.CreateDirectory(Path.Join(root, "a_files"));
            var picture = Path.Join(root, "a_files", "b.png");
            File.WriteAllBytes(picture, [1, 2, 3]);
            Assert.Equal(Cetox.Core.Actions.ActKind.Done, new ShellRecycleBin().Recycle(page).Kind);
            Assert.False(File.Exists(page));
            Assert.True(File.Exists(picture), "the connected folder went into the Recycle Bin with the page");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
