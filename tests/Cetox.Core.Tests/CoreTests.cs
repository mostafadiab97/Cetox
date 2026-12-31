using Cetox.Core;
using Cetox.Core.Processes;
using Cetox.Core.Reports;
using Cetox.Core.Startup;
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
        Assert.Null(WindowsNaming.FullBuild(null, 5));
        Assert.Equal("26100", WindowsNaming.FullBuild("26100", null));
        Assert.Equal("26100.4000", WindowsNaming.FullBuild("26100", 4000));
    }
}

public class PathPrivacyTests
{
    [Theory]
    [InlineData(@"C:\Users\someone\AppData\Local", @"C:\Users\someone", @"%USERPROFILE%\AppData\Local")]
    [InlineData(@"C:\Users\someone", @"C:\Users\someone\", "%USERPROFILE%")]
    [InlineData(@"C:\Users\someoneelse\x", @"C:\Users\someone", @"C:\Users\(user)\x")]
    [InlineData(@"D:\Users\SOMEON~1\x", @"C:\Users\someone", @"D:\Users\(user)\x")]
    [InlineData(@"C:\Users\Public\Videos", @"C:\Users\someone", @"C:\Users\Public\Videos")]
    [InlineData(@"D:\Data", @"C:\Users\someone", @"D:\Data")]
    [InlineData(@"c:\users\SOMEONE\a", @"C:\Users\someone", @"%USERPROFILE%\a")]
    [InlineData(@"C:\Users\someone\OneDrive - Contoso Ltd\Docs", @"C:\Users\someone", @"%USERPROFILE%\OneDrive (work)\Docs")]
    [InlineData(@"C:\Users\someone\OneDrive\Docs", @"C:\Users\someone", @"%USERPROFILE%\OneDrive\Docs")]
    public void Hides_user_names_and_the_work_name(string path, string profile, string expected) =>
        Assert.Equal(expected, PathPrivacy.Mask(path, profile));
}

public class StartupCommandTests
{
    [Theory]
    [InlineData("\"C:\\Program Files\\App\\app.exe\" --minimized", "C:\\Program Files\\App\\app.exe")]
    [InlineData("C:\\Program Files\\App\\app.exe -tray", "C:\\Program Files\\App\\app.exe")]
    [InlineData("C:\\Tools\\tool.exe", "C:\\Tools\\tool.exe")]
    [InlineData("rundll32.exe shell32.dll,Control_RunDLL", "rundll32.exe")]
    [InlineData("C:\\a\\script.cmd arg", "C:\\a\\script.cmd")]
    [InlineData("   ", null)]
    [InlineData("\"", null)]
    public void Finds_the_program(string command, string? expected) => Assert.Equal(expected, StartupCommand.ExecutablePath(command));

    [Theory]
    [InlineData(null, true)]
    [InlineData(new byte[0], true)]
    [InlineData(new byte[] { 2, 0, 0 }, true)]
    [InlineData(new byte[] { 6, 0 }, true)]
    [InlineData(new byte[] { 3, 0, 0 }, false)]
    [InlineData(new byte[] { 7 }, false)]
    public void Reads_the_on_off_state_like_Task_Manager(byte[]? value, bool enabled) => Assert.Equal(enabled, StartupCommand.IsEnabled(value));
}

public class AppUsageTests
{
    [Fact]
    public void Groups_by_program_and_measures_processor_share()
    {
        var before = new[]
        {
            new ProcessSample(1, "browser", 100, TimeSpan.FromMilliseconds(1000), "Browser"),
            new ProcessSample(2, "browser", 300, TimeSpan.FromMilliseconds(500), null),
            new ProcessSample(3, "editor", 50, TimeSpan.FromMilliseconds(10), null),
        };
        var after = new[]
        {
            new ProcessSample(1, "browser", 100, TimeSpan.FromMilliseconds(1400), "Browser"), // +400 ms
            new ProcessSample(2, "browser", 300, TimeSpan.FromMilliseconds(900), null),       // +400 ms
            new ProcessSample(3, "editor", 50, TimeSpan.FromMilliseconds(10), null),          // idle
            new ProcessSample(4, "new", 10, TimeSpan.FromMilliseconds(5), null),              // started in between
        };
        var apps = AppUsageCalculator.Calculate(before, after, TimeSpan.FromSeconds(1), processorCount: 4);
        var browser = apps[0];
        Assert.Equal("browser", browser.Name);
        Assert.Equal(2, browser.ProcessCount);
        Assert.Equal(400, browser.PrivateBytes);
        Assert.Equal(20.0, browser.CpuPercent, 3); // 800 ms of 4 cores × 1000 ms
        Assert.Equal("Browser", browser.Description);
        Assert.Equal(0.0, apps.Single(a => a.Name == "editor").CpuPercent);
        Assert.Equal(0.0, apps.Single(a => a.Name == "new").CpuPercent);
    }

    [Fact]
    public void Unreadable_processor_time_is_unknown_not_zero()
    {
        var s = new[] { new ProcessSample(9, "system-ish", 10, null, null) };
        var app = Assert.Single(AppUsageCalculator.Calculate(s, s, TimeSpan.FromSeconds(1), 2));
        Assert.True(app.CpuUnknown);
    }
}

public class HealthReportTests
{
    private static readonly WindowsFacts Win = new("Windows 10 Pro", "24H2", "26100", 4000);

    /// <summary>Review F-10: the text and the PDF hold the same facts (every line and figure of the PDF's outline is in
    /// the text), memory included, and the text carries the action log too.</summary>
    // Requirement: REP-01
    [Fact]
    public void Text_and_PDF_hold_the_same_facts_with_memory_and_the_log()
    {
        var drives = new[] { new DriveFacts("C:", 512_110_190_592L, 32L * 1024 * 1024 * 1024) };
        var startup = new[] { new StartupItem("Helper", "\"C:\\h.exe\"", "C:\\h.exe", StartupScope.ThisUser, StartupSource.RegistryRun, true, "Maker", null, true) };
        var running = new[] { new AppUsage("browser", "Browser", 3, 900L * 1024 * 1024, 12.5, false) };
        var status = new[] { new Cetox.Core.Status.StatusCheck(Cetox.Core.Status.CheckArea.Updates, "Restart", Cetox.Core.Status.CheckState.Attention, "A restart is waiting") };
        var input = new ReportInput("0.13.0", new DateTimeOffset(2026, 12, 21, 16, 30, 0, TimeSpan.Zero), Win, drives, null, startup, running, null,
            Status: status, Memory: new MemoryFacts(16L << 30, 7L << 30));
        string[] log = ["2026-12-21 10:00  Holding area: 3 files, 3 ✓ · 0 —"];
        var text = HealthReport.Build(Texts.English, input, log);
        var doc = ReportOutline.Build(Texts.English, input, log);
        foreach (var line in doc.Summary.Lines.Concat(doc.Sections.SelectMany(s => s.Cards.SelectMany(c => c.Lines))))
        {
            Assert.Contains(line.Text, text, StringComparison.Ordinal);
            if (line.Figure is { } f) Assert.Contains(f, text, StringComparison.Ordinal);
        }
        Assert.Contains("Memory: 9.0 GB in use of 16.0 GB", text, StringComparison.Ordinal);
        Assert.Contains(Texts.English.ReportLogHeading, text, StringComparison.Ordinal);
        Assert.Contains("Holding area: 3 files", text, StringComparison.Ordinal);
    }

    /// <summary>Helper review 0.13, 1: the log in the reports hides what the diagnostic copy hides.</summary>
    // Requirement: NEV-07, REP-02
    [Fact]
    public void The_log_in_the_reports_hides_names_accounts_and_the_company()
    {
        const string profile = @"C:\Users\alex.smith";
        var log = string.Join("\n",
            @"2026-12-21 10:00  Left in a holding folder: D:\Cetox Holding\S-1-5-21-1111-2222-3333-1001\b1\C\Users\alex.smith\OneDrive - Contoso\wedding.jpg",
            @"2026-12-21 10:01  Removed for good: C:\Users\bob\Documents\salary 2026.xlsx",
            "2026-12-21 10:02  Moved to the holding area on DESKTOP-7Q2: 3 files");
        var text = string.Join("\n", HealthReport.MaskLog(Texts.English, log, profile, "alex.smith", "DESKTOP-7Q2"));
        foreach (var secret in new[] { "alex.smith", "Contoso", "wedding", "S-1-5-21", "bob", "salary", "DESKTOP-7Q2" })
            Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(3, HealthReport.MaskLog(Texts.English, log, profile, "alex.smith", "DESKTOP-7Q2").Length);
    }

    /// <summary>Q60 A: the PC name is in the text and the PDF only when the user ticked it.</summary>
    // Requirement: REP-02
    [Fact]
    public void The_PC_name_is_in_the_reports_only_when_asked_for()
    {
        var plain = new ReportInput("0.13.0", DateTimeOffset.Now, Win, [], null, null, null, null);
        Assert.DoesNotContain(Texts.English.ReportPcName, HealthReport.Build(Texts.English, plain), StringComparison.Ordinal);
        Assert.DoesNotContain(ReportOutline.Build(Texts.English, plain).AllText(), l => l.Contains(Texts.English.ReportPcName, StringComparison.Ordinal));
        var asked = plain with { PcName = "EXAMPLE-PC" };
        Assert.Contains("PC name: EXAMPLE-PC", HealthReport.Build(Texts.English, asked), StringComparison.Ordinal);
        Assert.Contains(ReportOutline.Build(Texts.English, asked).AllText(), l => l.Contains("PC name: EXAMPLE-PC", StringComparison.Ordinal));
    }

    [Fact]
    public void A_status_that_could_not_be_read_is_said_in_the_text_too()
    {
        var input = new ReportInput("0.13.0", DateTimeOffset.Now, Win, [], null, null, null, null);
        Assert.Contains(Texts.English.ReportStatusNotChecked, HealthReport.Build(Texts.English, input), StringComparison.Ordinal);
        Assert.Contains(Texts.English.ReportMemoryUnknown, HealthReport.Build(Texts.English, input), StringComparison.Ordinal);
    }

    [Fact]
    public void Report_holds_what_it_is_given_and_flags_low_space()
    {
        var drives = new[] { new DriveFacts("C:", 512_110_190_592L, 32L * 1024 * 1024 * 1024), new DriveFacts("D:", null, null, "IOException") };
        var startup = new[] { new StartupItem("Helper", "\"C:\\h.exe\"", "C:\\h.exe", StartupScope.ThisUser, StartupSource.RegistryRun, true, "Maker", null, true) };
        var input = new ReportInput("0.1.0", new DateTimeOffset(2026, 12, 7, 16, 30, 0, TimeSpan.FromHours(2)), Win, drives, null, startup, null, null);
        var text = HealthReport.Build(Texts.English, input);
        Assert.Contains("Cetox version: 0.1.0", text);
        Assert.Contains("Edition: Windows 11 Pro", text);
        Assert.Contains("C: 32.0 GB free of 476.9 GB (6.7%)", text);
        Assert.Contains("Less than 10% free", text);
        Assert.Contains("D: could not be read", text);
        Assert.Contains("[On] Helper — Maker — You", text);
        Assert.Contains("No space scan yet.", text);
    }

    // Requirement: NEV-07, REP-02
    [Fact]
    public void Report_contains_no_pc_or_user_name()
    {
        // P-002: the report is pasted into chats and tickets, so it is built only from the facts passed in.
        var text = HealthReport.Build(Texts.English, new ReportInput("0.1.0", DateTimeOffset.Now, Win, [], null, null, null, null));
        Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_report_with_a_real_scan_hides_the_user_folder_and_the_work_name()
    {
        var profile = Directory.CreateTempSubdirectory("cetox-profile-").FullName;
        try
        {
            var work = Path.Join(profile, "OneDrive - Contoso Ltd");
            Directory.CreateDirectory(work);
            File.WriteAllBytes(Path.Join(work, "big.bin"), new byte[5000]);
            var scan = Cetox.Core.Space.SpaceScanner.Scan(profile);
            var text = HealthReport.Build(Texts.English, new ReportInput("0.1.0", DateTimeOffset.Now, Win, [], scan, null, null, profile));
            Assert.DoesNotContain(profile, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Contoso", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("OneDrive (work)", text);
            Assert.Contains("big.bin", text);
        }
        finally
        {
            Directory.Delete(profile, recursive: true);
        }
    }
}

/// <summary>Review R-05: a file whose real place is elsewhere is counted with its own words, not as "changed".</summary>
public sealed class ResultLineTests
{
    [Fact]
    public void Not_where_the_list_says_has_its_own_line()
    {
        var r = new Cetox.Core.Actions.BatchResult("b", Cetox.Core.Actions.RemoveWay.RecycleBin,
        [
            new(@"C:\a", 1, Cetox.Core.Actions.Outcome.SkippedChanged, "changed since the review"),
            new(@"H:\b", 1, Cetox.Core.Actions.Outcome.SkippedChanged, Cetox.Core.Actions.FileResult.ElsewhereReason),
            new(@"H:\c", 1, Cetox.Core.Actions.Outcome.SkippedChanged, Cetox.Core.Actions.FileResult.ElsewhereReason),
        ], true, true);
        var lines = r.LeftLines(Texts.English).ToList();
        Assert.Contains(Texts.English.ResultLeft(Cetox.Core.Actions.Outcome.SkippedChanged, 1), lines);
        Assert.Contains(Texts.English.ResultLeftElsewhere(2), lines);
        Assert.StartsWith("Not where the list says", Cetox.Core.Actions.BatchResult.LeftWord(Texts.English, r.Files[1]), StringComparison.Ordinal);
    }
}

/// <summary>Inbox 63: a holding list that could not be read back (over the size limit once fingerprinted) is refused
/// before the first file moves.</summary>
public sealed class HoldingListSizeTests
{
    private static Cetox.Core.Actions.HoldingManifest Batch(int files) => new(1, "20261222-101500-0a1b", "D:", DateTimeOffset.Now,
        Cetox.Core.Actions.HoldingManifest.Holding,
        Enumerable.Range(0, files).Select(i => new Cetox.Core.Actions.HeldEntry(
            $@"C:\Users\Example\AppData\Local\Temp\some program\cache folder\file number {i:D6}.tmp",
            $@"D:\Cetox Holding\S-1-5-21-1-2-3-1001\20261222-101500-0a1b\C\Users\Example\AppData\Local\Temp\some program\cache folder\file number {i:D6}.tmp", 4096)).ToList());

    [Fact]
    public void A_list_too_large_to_read_back_is_refused_and_a_normal_one_is_not()
    {
        Assert.False(Batch(20_000).TooLarge());
        var huge = Batch(200_000);
        Assert.True(huge.TooLarge());
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(huge.ToJson()) + 200_000L * 64 > Cetox.Core.Actions.HoldingManifest.MaxBytes,
            "the test list really is over the limit once fingerprinted");
    }
}

/// <summary>Inbox 64, review D-01: the ways are judged on the files planned now, not on everything offered.</summary>
public sealed class WayJudgementTests
{
    private static Cetox.Core.Actions.PlannedFile File(string path, long size) => new(path, size, DateTime.UtcNow, "big-old", path[..3], UserChose: true);

    // Requirement: WAY-05
    [Fact]
    public void Ticking_a_small_file_keeps_holding_and_the_Recycle_Bin_when_a_huge_one_stays_unticked()
    {
        const long GB = 1L << 30;
        var drives = new[] { new Cetox.Core.Actions.DriveSpace("C:", true, true, 40 * GB, false), new Cetox.Core.Actions.DriveSpace("D:", true, true, 30 * GB, true) };
        var bins = new Dictionary<string, Cetox.Core.Actions.BinRoom?> { ["C:"] = new(25 * GB, 1 * GB) };
        var small = new[] { File(@"C:\Users\Example\Videos\clip.mp4", 2 * GB) };
        var huge = File(@"C:\Users\Example\Videos\film.mkv", 60 * GB);
        var ticked = Cetox.Core.Actions.WayChooser.Judge(drives, "C:", small, bins);
        Assert.Contains("D:", ticked.HoldDrives);
        Assert.True(ticked.RecycleFits);
        var all = Cetox.Core.Actions.WayChooser.Judge(drives, "C:", [.. small, huge], bins);
        Assert.Empty(all.HoldDrives);           // what the review used to judge on: only "Delete permanently" left
        Assert.False(all.RecycleFits);
    }

    [Fact]
    public void A_drive_whose_Recycle_Bin_is_off_or_unread_does_not_fit()
    {
        var drives = Array.Empty<Cetox.Core.Actions.DriveSpace>();
        var files = new[] { File(@"E:\old.iso", 100) };
        Assert.False(Cetox.Core.Actions.WayChooser.Judge(drives, "C:", files, new Dictionary<string, Cetox.Core.Actions.BinRoom?> { ["E:"] = null }).RecycleFits);
        Assert.False(Cetox.Core.Actions.WayChooser.Judge(drives, "C:", files, new Dictionary<string, Cetox.Core.Actions.BinRoom?>()).RecycleFits);
    }
}
