using System.Buffers.Binary;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Battery capacity from Windows' battery device (0.15.0). A build machine has no battery, so the answer's
/// layout is tested with made-up bytes; the checklist compares it on a real laptop.</summary>
public sealed class BatteryReaderTests
{
    private const uint Own = 0x80000000;

    private static byte[] Answer(uint kind, uint design, uint full)
    {
        var b = new byte[36];
        BinaryPrimitives.WriteUInt32LittleEndian(b, kind);
        "LION"u8.CopyTo(b.AsSpan(8));
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(12), design);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(16), full);
        return b;
    }

    [Fact]
    public void The_capacities_are_read_and_anything_doubtful_is_not_known()
    {
        Assert.Equal((50_000u, 41_000u), BatteryReader.Parse(Answer(Own, 50_000, 41_000)));
        Assert.Null(BatteryReader.Parse(Answer(Own | 0x40000000, 100, 80)));       // percent, not milliwatt hours
        Assert.Null(BatteryReader.Parse(Answer(Own | 0x20000000, 50_000, 41_000))); // a UPS
        Assert.Null(BatteryReader.Parse(Answer(0, 50_000, 41_000)));               // a mouse, for example
        Assert.Null(BatteryReader.Parse(Answer(Own, 0xFFFFFFFF, 41_000)));
        Assert.Null(BatteryReader.Parse(Answer(Own, 50_000, 0)));
        Assert.Null(BatteryReader.Parse(new byte[8]));
    }

    [Fact]
    public void A_PC_without_a_battery_gives_no_error()
    {
        var facts = BatteryReader.Read();
        if (facts is not null) Assert.True(facts.DesignCapacity > 0 && facts.FullChargeCapacity > 0);
    }
}
