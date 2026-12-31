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

    // Requirement: REP-04
    [Theory]
    [InlineData(@"C:\Users\Alex\Downloads\Trip\Day 1\IMG_0001.jpg", @"%USERPROFILE%\Downloads\…\(.jpg file)")]
    [InlineData(@"C:\Users\Alex\Videos\Wedding of Sam and Kim\", @"%USERPROFILE%\Videos\…\")]
    [InlineData(@"C:\Users\Alex\Downloads", @"%USERPROFILE%\Downloads")]
    [InlineData(@"C:\Users\Alex", "%USERPROFILE%")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Google\Chrome\User Data\Default\Cache", @"%USERPROFILE%\AppData\Local\Google\Chrome\…")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Microsoft\Outlook\alex.smith@example.com\x.ost", @"%USERPROFILE%\AppData\Local\Microsoft\Outlook\…\(.ost file)")]
    [InlineData(@"C:/Users/Alex/Pictures/Holiday/beach.jpg", @"%USERPROFILE%\Pictures\…\(.jpg file)")]
    [InlineData(@"C:\Users\Alex\AppData\Roaming\Notes\alex diary.db", @"%USERPROFILE%\AppData\Roaming\Notes\(.db file)")]
    [InlineData(@"C:\Users\Bob\Documents\salary 2026.xlsx", @"C:\Users\(user)\Documents\(.xlsx file)")]
    [InlineData(@"C:\Users\Alex\OneDrive - Contoso\Documents\plan.docx", @"%USERPROFILE%\OneDrive (work)\…\(.docx file)")]
    [InlineData(@"C:\Windows\SoftwareDistribution\Download\abc.cab", @"C:\Windows\SoftwareDistribution\Download\abc.cab")]
    [InlineData(@"C:\Program Files\Some App\cache\x.dat", @"C:\Program Files\Some App\cache\x.dat")]
    [InlineData(@"D:\Family photos\2024\beach.jpg", @"D:\…\(.jpg file)")]
    [InlineData(@"D:\Cetox Holding\S-1-5-21-1-2-3-1001\20261221-090000-abcd\C\Users\Alex\Downloads\a.zip", @"D:\Cetox Holding\(account)\20261221-090000-abcd\…\(.zip file)")]
    [InlineData(@"C:\Users", @"C:\Users")]
    [InlineData(@"C:\pagefile.sys", @"C:\pagefile.sys")]
    [InlineData(@"C:\Users\Alex\Client X\offer.docx", @"%USERPROFILE%\…\(.docx file)")]
    [InlineData(@"C:\Users\Alex\Client X", @"%USERPROFILE%\…")]
    [InlineData(@"C:\Users\Alex\.nuget\packages", @"%USERPROFILE%\.nuget\…")]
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

    /// <summary>Review 0.11, 5: each way a personal name got through.</summary>
    // Requirement: REP-04
    [Theory]
    [InlineData(@"Access to the path 'C:\Users\Alex\Documents\Mum's party\cake.jpg' is denied.", "party", "cake")]
    [InlineData(@"Could not find a part of the path C:\Users\Alex\Documents\Tax return 2025\Smith family.pdf", "Smith", "return")]
    [InlineData(@"info batch: Thunderbird ""C:\Users\Alex\AppData\Roaming\Thunderbird\Profiles\Alex Smith Work\a.msf""", "Smith", "Work")]
    [InlineData(@"info look: a.smith@example.com and alex.smith signed in", "alex.smith", "example.com")]
    [InlineData(@"System.IO.FileNotFoundException: Could not find file 'C:\Users\Alex\OneDrive - Contoso\Budget\Salaries.xlsx'.", "Contoso", "Salaries")] // a crash record (X-05)
    [InlineData(@"HttpRequestException: No such host is known. (proxy.contoso.example:8080)", "contoso", "8080")] // an update error (X-09)
    [InlineData(@"The proxy tunnel request to proxy 'http://proxy.contoso.example:8080/' failed with status code '407'.", "contoso", "8080")]
    public void Personal_names_never_get_through(string line, string hidden1, string hidden2)
    {
        var masked = Mask(line);
        Assert.DoesNotContain(hidden1, masked, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(hidden2, masked, StringComparison.Ordinal);
    }

    /// <summary>Review 0.15, M2: a dot in a folder's name, and the account number in Windows' own folders.</summary>
    [Fact]
    public void A_folder_with_a_dot_and_an_account_number_do_not_get_through()
    {
        Assert.Equal(@"%USERPROFILE%\…", Cetox.Core.Reports.PathPrivacy.Shown(T, @"C:\Users\Alex\John.Doe", Profile, hideNames: true, folder: true));
        Assert.Equal(@"D:\…", Cetox.Core.Reports.PathPrivacy.Shown(T, @"D:\Client.Smith", Profile, hideNames: true, folder: true));
        Assert.DoesNotContain("1001", Cetox.Core.Reports.PathPrivacy.Shown(T, @"C:\$Recycle.Bin\S-1-5-21-1-2-3-1001\$RAB12.mp4", Profile, hideNames: true), StringComparison.Ordinal);
        // Second pass: a copied folder's entry ends with a backslash; a work account's number has another form.
        Assert.Equal(@"%USERPROFILE%\Documents\…\", Cetox.Core.Reports.PathPrivacy.Shown(T, @"C:\Users\Alex\Documents\John.Doe\", Profile, hideNames: true));
        Assert.DoesNotContain("4444", Mask("info admin: S-1-12-1-1111-2222-3333-4444 asked"), StringComparison.Ordinal);
        Assert.Contains("(12:30)", Mask("info watch: started (12:30)"), StringComparison.Ordinal); // a time is not a server
    }

    [Fact]
    public void The_user_name_inside_another_word_is_left_alone()
    {
        var masked = DiagnosticMask.Mask(T, "info look: scanning done", Profile, "can", "PC1");
        Assert.Contains("scanning", masked, StringComparison.Ordinal); // "sc<user>ning" would give the name away
    }

    /// <summary>Review 0.11, 4: a Persian or Thai calendar on the PC must not change the file names Cetox reads back.</summary>
    [Theory]
    [InlineData("fa-IR")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public void The_log_keeps_its_lines_whatever_the_PCs_calendar(string culture)
    {
        var before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(culture);
            var now = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(2));
            var log = new DiagnosticLog(_folder, () => now);
            log.Write("info", "test", "first");
            log.Prune(now);
            log.Write("info", "test", "second");
            Assert.Equal(["diag-20261221.log"], Directory.GetFiles(_folder).Select(Path.GetFileName));
            Assert.Contains("first", log.ReadAll(), StringComparison.Ordinal);
            Assert.Contains("2026-12-21", log.ReadAll(), StringComparison.Ordinal);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = before; }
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
