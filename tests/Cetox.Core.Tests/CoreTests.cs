using Cetox.Core;
using Xunit;

namespace Cetox.Core.Tests;

public class SizeFormatTests
{
    [Theory]
    [InlineData(0L, "0 bytes")]
    [InlineData(1023L, "1023 bytes")]
    [InlineData(1024L, "1.0 KB")]
    [InlineData(1536L, "1.5 KB")]
    [InlineData(512L * 1024 * 1024 * 1024, "512.0 GB")]
    [InlineData(512_110_190_592L, "476.9 GB")] // a "512 GB" SSD as Explorer shows it
    public void Formats_like_Explorer(long bytes, string expected) => Assert.Equal(expected, SizeFormat.Bytes(bytes));

    [Fact]
    public void Rejects_negative_sizes() => Assert.Throws<ArgumentOutOfRangeException>(() => SizeFormat.Bytes(-1));
}

public class WindowsNamingTests
{
    [Fact]
    public void Windows_11_reports_itself_as_10_and_is_corrected() =>
        Assert.Equal("Windows 11 Pro", WindowsNaming.FriendlyName("Windows 10 Pro", "26100"));

    [Fact]
    public void Windows_10_stays_Windows_10() =>
        Assert.Equal("Windows 10 Pro", WindowsNaming.FriendlyName("Windows 10 Pro", "19045"));

    [Fact]
    public void Missing_values_stay_missing()
    {
        Assert.Null(WindowsNaming.FriendlyName(null, "26100"));
        Assert.Equal("Windows 10 Pro", WindowsNaming.FriendlyName("Windows 10 Pro", null));
        Assert.Null(WindowsNaming.FullBuild(null, 5));
        Assert.Equal("26100", WindowsNaming.FullBuild("26100", null));
        Assert.Equal("26100.4000", WindowsNaming.FullBuild("26100", 4000));
    }
}

public class SmokeReportTests
{
    private static readonly WindowsFacts Win = new("Windows 10 Pro", "24H2", "26100", 4000);

    [Fact]
    public void Report_holds_what_it_is_given()
    {
        var drives = new[] { new DriveFacts("C:", 512_110_190_592L, 64L * 1024 * 1024 * 1024), new DriveFacts("D:", null, null, "IOException") };
        var text = SmokeReport.Build(Texts.English, "0.0.1", new DateTimeOffset(2026, 12, 7, 16, 30, 0, TimeSpan.FromHours(2)), Win, drives);
        Assert.Contains("Cetox version: 0.0.1", text);
        Assert.Contains("Edition: Windows 11 Pro", text);
        Assert.Contains("Version: 24H2", text);
        Assert.Contains("Build: 26100.4000", text);
        Assert.Contains("C: 64.0 GB free of 476.9 GB (13.4%)", text);
        Assert.Contains("D: could not be read", text);
        Assert.Contains("2026-12-07 16:30 +02:00", text);
    }

    [Fact]
    public void Report_contains_no_pc_or_user_name()
    {
        // P-002: the report is pasted into chats and tickets, so it is built only from the facts passed in.
        var text = SmokeReport.Build(Texts.English, "0.0.1", DateTimeOffset.Now, Win, []);
        Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"\Users\", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Unknown_windows_facts_say_unknown()
    {
        var text = SmokeReport.Build(Texts.English, "0.0.1", DateTimeOffset.Now, new WindowsFacts(null, null, null, null), []);
        Assert.Contains("Edition: unknown", text);
        Assert.Contains("Build: unknown", text);
    }
}
