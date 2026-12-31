using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The Recycle Bin's room and what arrived in it (WAY-04, NEV-05).</summary>
public sealed class BinTests
{
    [Theory]
    [InlineData(100, 0, 100, 100, true)]
    [InlineData(100, 90, 10, 10, true)]
    [InlineData(100, 90, 11, 5, false)]  // would push out what is in it already
    [InlineData(100, 0, 101, 50, false)]
    [InlineData(100, 0, 60, 101, false)] // one file larger than the bin
    [InlineData(0, 0, 0, 0, false)]      // no bin at all
    public void A_batch_fits_only_next_to_what_is_in_the_bin(long capacity, long used, long batch, long largest, bool fits) =>
        Assert.Equal(fits, new BinRoom(capacity, used).Fits(batch, largest));

    private static Dictionary<string, long> Bins(long c, long d) => new() { ["C:"] = c, ["D:"] = d };

    /// <summary>NEV-05: files handed over that did not arrive are said; other programs filling the bin never hide them by a
    /// negative number, and a bin that cannot be counted any more is no reason for a warning that may be false.</summary>
    [Fact]
    public void Fewer_items_than_handed_over_are_noticed()
    {
        Assert.Equal(0, BinCount.Shortfall(Bins(5, 1), d => d == "C:" ? 8 : 1, 3));
        Assert.Equal(2, BinCount.Shortfall(Bins(5, 1), d => d == "C:" ? 6 : 1, 3));
        Assert.Equal(1, BinCount.Shortfall(Bins(5, 1), d => d == "C:" ? 6 : 2, 3)); // two drives added up
        Assert.Equal(0, BinCount.Shortfall(Bins(5, 1), d => 50, 3));
        Assert.Equal(0, BinCount.Shortfall(Bins(5, 1), d => d == "C:" ? null : 1, 3));
    }
}
