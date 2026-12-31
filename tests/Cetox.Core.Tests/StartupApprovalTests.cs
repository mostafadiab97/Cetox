using Cetox.Core.Startup;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class StartupApprovalTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

    // Requirement: APP-01
    [Fact]
    public void Off_writes_what_Task_Manager_writes_and_on_turns_it_back()
    {
        var off = StartupApproval.Set(null, on: false, Now)!;
        Assert.Equal(12, off.Length);
        Assert.Equal(0x03, off[0]);
        Assert.Equal(Now.ToFileTimeUtc(), BitConverter.ToInt64(off, 4));
        Assert.False(StartupCommand.IsEnabled(off));
        var on = StartupApproval.Set(off, on: true, Now)!;
        Assert.Equal(0x02, on[0]);
        Assert.Equal(0, BitConverter.ToInt64(on, 4));
        Assert.True(StartupCommand.IsEnabled(on));
    }

    [Fact]
    public void A_32_bit_entry_keeps_its_kind()
    {
        byte[] current = [0x06, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        Assert.Equal(0x07, StartupApproval.Set(current, on: false, Now)![0]);
        Assert.Equal(0x06, StartupApproval.Set(StartupApproval.Set(current, on: false, Now), on: true, Now)![0]);
    }

    [Theory]
    [InlineData(new byte[] { 0x09, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 })]
    [InlineData(new byte[] { 0x02, 0, 0 })]
    [InlineData(new byte[] { 0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 })]
    public void A_value_Cetox_does_not_recognise_is_left_alone(byte[] current)
    {
        Assert.Null(StartupApproval.Set(current, on: false, Now));
        Assert.Null(StartupApproval.Set(current, on: true, Now));
    }

    [Fact]
    public void The_original_value_is_never_changed_in_place()
    {
        byte[] current = [0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        StartupApproval.Set(current, on: false, Now);
        Assert.Equal(0x02, current[0]);
    }
}
