using Cetox.Core;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Reports;
using Cetox.Core.Startup;
using Cetox.Core.Status;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Review R-11: a reader of Windows that hangs is started once, not again at every "Look again"; one odd error costs
/// only its own line.</summary>
public sealed class ReaderTests
{
    [Fact]
    public async Task A_reader_that_hangs_is_not_started_again()
    {
        using var open = new ManualResetEventSlim();
        var started = 0;
        var readers = new LimitedReaders(TimeSpan.FromSeconds(1)); // a busy build machine needed more than 0.1 s to start "other"
        int Read() { Interlocked.Increment(ref started); open.Wait(); return 7; }
        Assert.Equal(-1, await readers.Read("slow", Read, -1));
        Assert.Equal(-1, await readers.Read("slow", Read, -1));
        Assert.Equal(1, started);
        Assert.Equal(3, await readers.Read("other", () => 3, -1)); // the others are not held up
        open.Set();
        for (var i = 0; i < 100 && await readers.Read("slow", Read, -1) != 7; i++) await Task.Delay(20);
        Assert.Equal(7, await readers.Read("slow", Read, -1)); // answered again: read anew
        Assert.True(started > 1);
    }

    /// <summary>Helper review 0.17, 2: an answer that came too late is old by the next look, so Windows is asked anew.</summary>
    // Requirement: NEV-06
    [Fact]
    public async Task A_late_answer_is_never_shown_as_the_present_one()
    {
        using var open = new ManualResetEventSlim();
        var ended = new TaskCompletionSource();
        var readers = new LimitedReaders(TimeSpan.FromMilliseconds(200));
        Assert.Equal("?", await readers.Read("state", () => { open.Wait(); ended.SetResult(); return "old"; }, "?"));
        open.Set();
        await ended.Task;
        await Task.Delay(100); // the old answer is put aside right after the reader ends
        Assert.Equal("new", await readers.Read("state", () => "new", "?"));
    }

    [Fact]
    public async Task A_reader_that_fails_says_not_known()
    {
        var readers = new LimitedReaders(TimeSpan.FromSeconds(5));
        Assert.Equal("?", await readers.Read<string>("bad", () => throw new BadImageFormatException(), "?"));
        Assert.Equal("fine", await readers.Read("bad", () => "fine", "?"));
        Assert.Null(LimitedReaders.Part<bool?>("part", () => throw new NotImplementedException(), null));
        Assert.True(LimitedReaders.Part<bool?>("part", () => true, null));
    }

    /// <summary>Review R-15, second review R-17: updates that are not Windows updates, by number and pattern, in any language.</summary>
    [Theory]
    [InlineData("Update für die Microsoft Defender Antivirus-Antischadsoftwareplattform - KB4052623 (Version 4.18.1)", false)]
    [InlineData("Mise à jour de la veille de sécurité pour Microsoft Defender - KB2267602", false)]
    [InlineData("9NMPJ99VJBWV-Microsoft.YourPhone", false)]
    [InlineData("2026-12 Kumulatives Update für Windows 11 (KB5071234)", true)]
    public void Only_Windows_updates_count_whatever_the_language(string title, bool counts) => Assert.Equal(counts, UpdateHistory.Counts(title));

    [Theory]
    [InlineData("12/9/2026", "2026-12-09")] // as Windows writes it
    [InlineData("15/9/2026", "2026-09-15")] // cannot be a month
    [InlineData("09.12.2026", "2026-12-09")] // with dots: the day first
    [InlineData("2026-12-09", "2026-12-09")]
    [InlineData("20261209", "2026-12-09")]
    [InlineData("01dd2b0f8a2f4000", null)] // a raw file time of 2024 to 2025 is checked below
    [InlineData("3/4/2031", null)] // later than now: not believed
    [InlineData("soon", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void The_date_of_a_hot_fix_is_read_in_its_known_forms(string? text, string? expected)
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Local);
        var read = UpdateHistory.InstalledOn(text, now);
        if (text?.Length == 16) Assert.Equal(DateTime.FromFileTimeUtc(Convert.ToInt64(text, 16)).ToLocalTime().Date, read);
        else Assert.Equal(expected, read?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void BitLocker_names_the_drive_Windows_is_on()
    {
        var t = Texts.English;
        var facts = new SecurityFacts(true, "2.0", true, OnOff.On, [], true, [new DriveEncryption("C:", OnOff.Off)], WindowsDrive: "D:");
        var titles = StatusEvaluator.Security(t, facts).Select(c => c.Title).ToList();
        Assert.Contains(t.CheckBitLocker("D:"), titles);
        Assert.Contains(t.CheckBitLocker("C:"), titles);
    }

    /// <summary>Review R-09: Downloads where Windows keeps it, also after the user moved it.</summary>
    [Fact]
    public void Old_downloads_are_looked_for_where_Windows_keeps_Downloads()
    {
        var place = CleanupCatalog.All.Single(p => p.Id == CleanupCatalog.OldDownloads);
        Assert.Equal(["{Downloads}"], place.Paths);
    }

    /// <summary>Review D-15: nothing in a folder that a cloud program keeps the same elsewhere, but what lies beside it in the same
    /// folder of the user may go when the user ticked it.</summary>
    // Requirement: NEV-01, DUP-06
    [Fact]
    public void Files_in_another_cloud_folder_are_refused_and_those_beside_it_are_not()
    {
        const string pictures = @"C:\Users\Alex\Pictures", cloud = pictures + @"\iCloud Photos";
        var guard = new SafetyGuard([@"C:\Windows"], [@"C:\Users\Alex"], [pictures], [cloud]);
        PlannedFile Ticked(string path) => new(path, 1, DateTime.UnixEpoch, "big-old-files", pictures, UserChose: true);
        Assert.Equal(Reasons.ProtectedFolder, guard.Refuse(Ticked(cloud + @"\2020\a.jpg")));
        Assert.Null(guard.Refuse(Ticked(pictures + @"\2020\a.jpg")));
        Assert.Null(guard.Refuse(Ticked(pictures + @"\iCloud Photos old\a.jpg"))); // a name that only begins the same
        Assert.NotNull(guard.RefuseFolder(Ticked(cloud)));
        Assert.Null(guard.RefuseFolder(Ticked(pictures + @"\2020")));
        var place = new PlannedFile(@"C:\Cache\x\a.tmp", 1, DateTime.UnixEpoch, "t", @"C:\Cache\x");
        Assert.NotNull(new SafetyGuard([], [], [], [@"C:\Cache\x\Cloud"]).Refuse(place)); // a cache place never holds one
        Assert.Null(new SafetyGuard([], [], [], [@"C:\Cache\y"]).Refuse(place));
    }

    // Requirement: APP-04
    [Theory]
    [InlineData(@"C:\Windows\System32\SecurityHealthSystray.exe", StartupHelp.Security)]
    [InlineData(@"C:\Users\Alex\AppData\Roaming\SecurityHealthSystray.exe", null)] // a trusted name in a wrong place: nothing is said
    [InlineData(@"C:\Windows Tools\SecurityHealthSystray.exe", null)]
    [InlineData(@"C:\Program Files\Synaptics\SynTP\syntpenh.exe", StartupHelp.Touchpad)]
    [InlineData(@"C:\Users\Alex\AppData\Roaming\Spotify\Spotify.exe", StartupHelp.StartsWhenOpened)]
    [InlineData(@"C:\Users\Alex\AppData\Local\Something\Else.exe", null)]
    [InlineData(null, null)]
    public void Only_known_startup_apps_get_a_line(string? program, StartupHelp? expected)
    {
        var item = new StartupItem("x", program ?? "", program, StartupScope.ThisUser, StartupSource.RegistryRun, true, null, null, FileExists: true, Key: "x");
        Assert.Equal(expected, StartupGuide.For(item));
        Assert.Null(StartupGuide.For(item with { FileExists = false }));
        foreach (var help in Enum.GetValues<StartupHelp>())
            Assert.Matches(help is StartupHelp.StartsWhenOpened ? "turn off" : "leave it on", Texts.English.StartupHelp(help));
    }

    private static ReportDocument ReportWith(params StartupItem[] startup) => ReportOutline.Build(Texts.English,
        new ReportInput("0.17.0", DateTimeOffset.Now, new WindowsFacts("Windows 11 Pro", "25H2", "26200", 1), [], null, startup, null, null));

    /// <summary>Review F-16: an app that starts with Windows is no warning in the report; one Cetox could not read is marked.</summary>
    // Requirement: NEV-06
    [Fact]
    public void A_startup_app_that_is_on_is_no_warning_in_the_report()
    {
        var on = new StartupItem("Helper", "h.exe", null, StartupScope.ThisUser, StartupSource.RegistryRun, true, "Maker", null, true);
        var lines = ReportWith(on, on with { Name = "Off", Enabled = false }, on with { Name = "Odd", StateKnown = false })
            .Sections.Single(s => s.Id == "startup").Cards.SelectMany(c => c.Lines).ToList();
        CheckState? State(string name) => lines.Single(l => l.Text.StartsWith(name, StringComparison.Ordinal)).State;
        Assert.Null(State("Helper"));
        Assert.Null(State("Off"));
        Assert.Equal(CheckState.Unknown, State("Odd"));
        Assert.Equal(Texts.English.StateOn, lines.Single(l => l.Text.StartsWith("Helper", StringComparison.Ordinal)).Figure);
    }

    /// <summary>Helper review 0.17, 1: programs name their scheduled tasks after the account and the PC.</summary>
    // Requirement: NEV-07, REP-02
    [Theory]
    [InlineData("Updater-1.0-EXAMPLE-PC-alex")]
    [InlineData("Startup Task-S-1-5-21-111-222-333-1001")]
    [InlineData("Sync_alex_EXAMPLE-PC")]
    [InlineData("Notes for alex@example.com")]
    public void Startup_names_show_no_account_and_no_PC_in_either_report(string name)
    {
        var task = new StartupItem(name, "h.exe", null, StartupScope.ThisUser, StartupSource.ScheduledTask, true, "Maker", null, true);
        var input = new ReportInput("0.17.0", DateTimeOffset.Now, new WindowsFacts("Windows 11 Pro", "25H2", "26200", 1), [], null, [task], null,
            @"C:\Users\alex", UserName: "alex", MachineName: "EXAMPLE-PC");
        foreach (var text in new[] { HealthReport.Build(Texts.English, input), string.Join("\n", ReportOutline.Build(Texts.English, input).AllText()) })
        {
            Assert.Contains("Maker", text, StringComparison.Ordinal); // the entry itself is there
            foreach (var hidden in new[] { "alex", "EXAMPLE-PC", "1001" }) Assert.DoesNotContain(hidden, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Helper review 0.17, 6: a place that is only linked is named in both reports, not left out as empty.</summary>
    // Requirement: NEV-06
    [Fact]
    public void A_linked_place_is_named_in_both_reports()
    {
        var item = new CleanupItem(CleanupCatalog.All[0], 0, 0, [], Linked: 1);
        var input = new ReportInput("0.17.0", DateTimeOffset.Now, new WindowsFacts("Windows 11 Pro", "25H2", "26200", 1), [], null, null, null, null, Cleanup: [item]);
        Assert.Contains(Texts.English.LinkedPlace(1), HealthReport.Build(Texts.English, input), StringComparison.Ordinal);
        Assert.Contains(Texts.English.LinkedPlace(1), ReportOutline.Build(Texts.English, input).AllText());
    }

    /// <summary>Review R-15: the PDF says when it cannot show a name; a plain report never does.</summary>
    [Theory]
    [InlineData("Helper – Größe, Привет, Ελλάδα ✓ → 5 °C", false)]
    [InlineData("微信", true)]
    [InlineData("برنامج", true)]
    [InlineData("Party 🎉", true)]
    public void The_PDF_knows_which_names_it_cannot_show(string name, bool says) =>
        Assert.Equal(says, ReportWith(new StartupItem(name, "h.exe", null, StartupScope.ThisUser, StartupSource.RegistryRun, true, "Maker", null, true)).HasSignsThePdfCannotShow());

    /// <summary>Review D-17: a place whose folder is really somewhere else is not counted and not planned, and the page says so.</summary>
    // Requirement: ACT-07, NEV-06
    [Fact]
    public void A_place_that_is_linked_elsewhere_is_neither_counted_nor_planned()
    {
        if (!OperatingSystem.IsWindows()) return; // the catalog's paths are Windows paths
        var root = Directory.CreateTempSubdirectory("cetox-linked-").FullName;
        try
        {
            foreach (var name in new[] { "here", "away" })
            {
                Directory.CreateDirectory(Path.Join(root, name));
                File.WriteAllBytes(Path.Join(root, name, "a.tmp"), new byte[100]);
            }
            var tokens = new Dictionary<string, string> { ["Temp"] = root };
            bool Elsewhere(string folder) => folder.EndsWith("away", StringComparison.Ordinal);
            var both = new CleanupLocation("t", CleanupGroup.Temporary, CleanupRisk.Safe, [@"{Temp}\here", @"{Temp}\away"]);
            var some = CleanupMeasurer.Measure(both, tokens, DateTimeOffset.Now, elsewhere: Elsewhere);
            Assert.Equal((100L, 1, 1), (some.Bytes, some.Files, some.Linked));
            Assert.Equal([Path.Join(root, "here", "a.tmp")], PlanBuilder.Files([both], tokens, DateTimeOffset.Now, elsewhere: Elsewhere).Select(f => f.Path));
            var all = CleanupMeasurer.Measure(both with { Paths = [@"{Temp}\away"] }, tokens, DateTimeOffset.Now, elsewhere: Elsewhere);
            Assert.Equal((0L, 1), (all.Bytes, all.Linked));
            Assert.Contains("another place", Texts.English.LinkedPlace(1), StringComparison.Ordinal);
        }
        finally { Directory.Delete(root, true); }
    }
}
