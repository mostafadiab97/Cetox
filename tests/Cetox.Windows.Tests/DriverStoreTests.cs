using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Windows' driver store read on this PC (documented SetupAPI calls). Removing a driver is not tested here:
/// CI cannot add or remove real drivers safely, so that is a checklist step on the test PC (0.9 plan section 6).</summary>
public sealed class DriverStoreTests
{
    [Fact]
    public void The_store_is_read_and_old_drivers_are_never_ones_a_device_uses()
    {
        var packages = DriverStore.Packages();
        var used = DriverStore.InUse();
        Assert.NotEmpty(used); // every PC has devices with drivers
        var old = DriverStore.Old();
        Assert.All(old, p => Assert.DoesNotContain(p.Inf, used));
        Assert.All(old, p => Assert.Contains(packages, q => q.Inf == p.Inf));
    }

    [Theory]
    [InlineData("05/17/2024,31.0.15.5244", 2024, "31.0.15.5244")]
    [InlineData("1/2/2020", 2020, "0.0")]
    [InlineData("", 1, "0.0")]
    public void DriverVer_lines_are_read(string text, int year, string version)
    {
        var (date, v) = DriverStore.DriverVer(text);
        Assert.Equal(year, date.Year);
        Assert.Equal(Version.Parse(version), v);
    }
}
