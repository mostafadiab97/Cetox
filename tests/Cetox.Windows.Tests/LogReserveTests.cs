using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Review D-05, R-02: on a completely full Windows drive the log line still gets written, once, from the
/// reserve kept for it; any other failure never uses the reserve.</summary>
public sealed class LogReserveTests : IDisposable
{
    private readonly string _folder = Path.Join(Path.GetTempPath(), "cetox-reserve-" + Guid.NewGuid().ToString("N")[..8]);

    private string Reserve => Path.Join(_folder, "log-reserve.bin");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void The_reserve_is_made_given_up_once_and_made_again()
    {
        LogReserve.Make(Reserve);
        Assert.Equal(LogReserve.Size, new FileInfo(Reserve).Length);
        LogReserve.TakeUsed();
        Assert.True(LogReserve.Release(Reserve));
        Assert.False(File.Exists(Reserve));
        Assert.True(LogReserve.TakeUsed());
        Assert.False(LogReserve.TakeUsed()); // said once
        Assert.False(LogReserve.Release(Reserve)); // nothing left to give
        LogReserve.Make(Reserve);
        Assert.True(File.Exists(Reserve));
    }

    [Fact]
    public void A_write_that_meets_a_full_disk_is_tried_once_more_after_the_reserve_is_given_up()
    {
        LogReserve.Make(Reserve);
        var tries = 0;
        var full = new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
        Assert.True(LogReserve.Write(() => ++tries == 2, () => tries == 1 ? full : null, Reserve));
        Assert.Equal(2, tries);
        Assert.False(File.Exists(Reserve));

        // Any other failure (a locked file, no rights) never takes the reserve.
        LogReserve.Make(Reserve);
        tries = 0;
        var locked = new IOException("in use", unchecked((int)0x80070020));
        Assert.False(LogReserve.Write(() => { tries++; return false; }, () => locked, Reserve));
        Assert.Equal(1, tries);
        Assert.True(File.Exists(Reserve));
    }
}
