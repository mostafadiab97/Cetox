using Cetox.Core.Diagnostics;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The diagnostic log (inbox 50): kept on this PC, rolling; the copy hides paths, the user and the PC.</summary>
public sealed class DiagnosticLogTests : IDisposable
{
    private const string Profile = @"C:\Users\Alex";
    private readonly string _folder = Path.Join(Path.GetTempPath(), "cetox-diag-" + Guid.NewGuid().ToString("N")[..8]);
    private static TextSet T => Texts.English;

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private static string Mask(string text) => DiagnosticMask.Mask(T, text, Profile, "Alex", "ALEX-LAPTOP");

    [Theory]
    [InlineData(@"C:\Users\Alex\Downloads\Trip\Day 1\IMG_0001.jpg", @"%USERPROFILE%\Downloads\…\(.jpg file)")]
    [InlineData(@"C:\Users\Alex\Videos\Wedding of Sam and Kim\", @"%USERPROFILE%\Videos\…\")]
    [InlineData(@"C:\Users\Alex\Downloads", @"%USERPROFILE%\Downloads")]
    [InlineData(@"C:\Users\Alex", "%USERPROFILE%")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Google\Chrome\User Data\Default\Cache", @"%USERPROFILE%\AppData\Local\Google\Chrome\User Data\Default\Cache")]
    [InlineData(@"C:\Users\Alex\AppData\Roaming\Notes\alex diary.db", @"%USERPROFILE%\AppData\Roaming\Notes\(.db file)")]
    [InlineData(@"C:\Users\Bob\Documents\salary 2026.xlsx", @"C:\Users\(user)\Documents\(.xlsx file)")]
    [InlineData(@"C:\Users\Alex\OneDrive - Contoso\Documents\plan.docx", @"%USERPROFILE%\OneDrive (work)\…\(.docx file)")]
    [InlineData(@"C:\Windows\SoftwareDistribution\Download\abc.cab", @"C:\Windows\SoftwareDistribution\Download\abc.cab")]
    [InlineData(@"C:\Program Files\Some App\cache\x.dat", @"C:\Program Files\Some App\cache\x.dat")]
    [InlineData(@"D:\Family photos\2024\beach.jpg", @"D:\…\(.jpg file)")]
    [InlineData(@"D:\Cetox Holding\S-1-5-21-1-2-3-1001\20261221-090000-abcd\C\Users\Alex\Downloads\a.zip", @"D:\Cetox Holding\(account)\20261221-090000-abcd\…\(.zip file)")]
    [InlineData(@"\\fileserver\team\budget.xlsx", @"\\(server)\…\(.xlsx file)")]
    public void A_path_is_hidden_like_the_report_and_more(string path, string expected) =>
        Assert.Equal("looked at \"" + expected + "\" now", Mask("looked at \"" + path + "\" now"));

    [Fact]
    public void Windows_messages_names_and_unquoted_paths_are_hidden_too()
    {
        var text = string.Join(Environment.NewLine,
            @"problem cleanup: skipped: UnauthorizedAccessException: Access to the path 'C:\Users\Alex\Documents\Tax 2025\return.pdf' is denied.",
            @"info start: Cetox 0.11.0 on ALEX-LAPTOP for alex, user folder C:\Users\Alex\Desktop\x.txt",
            @"info admin: account S-1-5-21-111-222-333-1001 asked");
        var masked = Mask(text);
        Assert.DoesNotContain("Alex", masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Tax 2025", masked, StringComparison.Ordinal);
        Assert.DoesNotContain("return", masked, StringComparison.Ordinal);
        Assert.DoesNotContain("S-1-5-21-111", masked, StringComparison.Ordinal);
        Assert.Contains(@"'%USERPROFILE%\Documents\…\(.pdf file)'", masked, StringComparison.Ordinal);
        Assert.Contains("<pc>", masked, StringComparison.Ordinal);
        Assert.Contains("(account)", masked, StringComparison.Ordinal);
        Assert.Contains("is denied.", masked, StringComparison.Ordinal);
    }

    [Fact]
    public void Lines_roll_over_seven_days_and_five_megabytes_and_writing_never_throws()
    {
        var now = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(2));
        var log = new DiagnosticLog(_folder, () => now);
        for (var day = 10; day >= 0; day--)
        {
            now = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(2)).AddDays(-day);
            log.Write("info", "test", $"day {day}");
            log.Prune(now);
        }
        var text = log.ReadAll();
        Assert.DoesNotContain("day 7", text, StringComparison.Ordinal);
        Assert.Contains("day 6", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("day 6", StringComparison.Ordinal) < text.IndexOf("day 0", StringComparison.Ordinal), "oldest first");

        var big = new string('x', 100_000);
        for (var i = 0; i < 80; i++) log.Write("info", "big", $"{i} {big}"); // about 8 MB
        log.Prune(now);
        var size = Directory.GetFiles(_folder).Sum(f => new FileInfo(f).Length);
        Assert.True(size <= DiagnosticLog.MaxBytes, $"{size} bytes kept");
        Assert.Contains("79 ", log.ReadAll(), StringComparison.Ordinal); // the newest lines stay

        var blocked = new DiagnosticLog(Path.Join(_folder, "day-20261221.log", "no")); // a file where the folder should be
        File.WriteAllText(Path.Join(_folder, "day-20261221.log"), "");
        blocked.Write("info", "test", "lost, quietly"); // never throws
    }

    [Fact]
    public void A_line_is_one_line_and_without_a_log_nothing_is_written()
    {
        var log = new DiagnosticLog(_folder);
        log.Write("problem", "batch", "first\nsecond");
        Assert.Single(log.ReadAll().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Diag.Use(null);
        Diag.Info("test", "goes nowhere"); // no log set: no file, no error
    }
}
