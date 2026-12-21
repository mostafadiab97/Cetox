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
            DefineDosDeviceW(RemoveDefinition | ExactMatchOnRemove, drive, target);
            Directory.Delete(target);
        }
    }

    private const uint RemoveDefinition = 0x2, ExactMatchOnRemove = 0x4;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool DefineDosDeviceW(uint flags, string deviceName, string? targetPath);
}
