using Cetox.Core.Overview;
using Cetox.Core.Reports;
using Cetox.Core.Status;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class StatusTests
{
    private static readonly TextSet T = Texts.English;
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    private static WindowsFacts Win(string version, string build = "26100", string? edition = "Professional") =>
        new("Windows 10 Pro", version, build, 1, edition);

    [Theory]
    [InlineData("24H2", "Professional", CheckState.Problem)]   // Home/Pro 24H2 ended 2026-10-13
    [InlineData("24H2", "Enterprise", CheckState.Fine)]        // Enterprise 24H2 until 2027-10-12
    [InlineData("23H2", "Enterprise", CheckState.Problem)]     // ended 2026-11-10
    [InlineData("25H2", "Core", CheckState.Fine)]
    [InlineData("26H2", "Professional", CheckState.Unknown)]   // not in the table: never called unsupported
    public void Windows_version_support_follows_microsofts_dates(string version, string edition, CheckState expected) =>
        Assert.Equal(expected, WindowsSupport.Check(T, Win(version, edition: edition), Now).State);

    [Fact]
    public void Windows_Server_is_not_judged_by_windows_11_dates() =>
        Assert.Equal(CheckState.Unknown, WindowsSupport.Check(T, new WindowsFacts("Windows Server 2025 Datacenter", "24H2", "26100", 1, "ServerDatacenter"), Now).State);

    [Fact]
    public void Windows_10_is_past_its_end()
    {
        Assert.Equal(new DateOnly(2025, 10, 14), WindowsSupport.EndOfUpdates(Win("22H2", "19045")));
        Assert.Equal(CheckState.Problem, WindowsSupport.Check(T, Win("22H2", "19045"), Now).State);
    }

    [Fact]
    public void Support_ending_within_two_months_is_worth_a_look() =>
        Assert.Equal(CheckState.Attention, WindowsSupport.Check(T, Win("25H2"), new DateTimeOffset(2027, 9, 1, 0, 0, 0, TimeSpan.Zero)).State);

    [Fact]
    public void Security_facts_become_plain_checks_and_unknown_is_never_a_problem()
    {
        var facts = new SecurityFacts(null, null, false, OnOff.On, [new AntivirusFacts("Defender", true, true)], true);
        var checks = StatusEvaluator.Security(T, facts).ToList();
        Assert.Equal(CheckState.Unknown, checks[0].State);   // TPM not readable
        Assert.Equal(CheckState.Attention, checks[1].State); // Secure Boot off
        Assert.Equal(CheckState.Fine, checks[2].State);
        Assert.Contains("Defender", checks[3].Summary, StringComparison.Ordinal);
        Assert.DoesNotContain(checks, c => c.State == CheckState.Problem);
    }

    [Fact]
    public void All_antivirus_off_is_a_problem()
    {
        var facts = new SecurityFacts(true, "2.0", true, OnOff.On, [new AntivirusFacts("Defender", false, true)], true);
        Assert.Equal(CheckState.Problem, StatusEvaluator.Security(T, facts).Single(c => c.Title == T.CheckAntivirus).State);
    }

    /// <summary>STA-01, STA-02, NEV-06 (inbox 109, 111): what Windows does not say is "not known": neither fine nor a problem.
    /// Off and out of date are never fine.</summary>
    [Theory]
    [InlineData(null, true, null, null, CheckState.Unknown)]   // up to date, but nobody knows whether it is on
    [InlineData(null, null, null, null, CheckState.Unknown)]   // listed, but its state cannot be read
    [InlineData(false, true, null, null, CheckState.Unknown)]  // one off, the other not readable: nobody knows
    [InlineData(true, null, null, null, CheckState.Unknown)]   // on, but whether it is up to date is not known
    [InlineData(true, false, null, null, CheckState.Attention)] // out of date
    [InlineData(false, true, false, true, CheckState.Problem)] // really all off
    [InlineData(null, null, true, true, CheckState.Fine)]      // one is known to be on and up to date: that is enough
    public void Antivirus_is_judged_only_by_what_is_known(bool? on1, bool? fresh1, bool? on2, bool? fresh2, CheckState expected)
    {
        var products = new List<AntivirusFacts> { new("First AV", on1, fresh1) };
        if (on2 is not null || fresh2 is not null || (on1 == false && expected == CheckState.Unknown)) products.Add(new("Second AV", on2, fresh2));
        var check = StatusEvaluator.Security(T, new SecurityFacts(true, "2.0", true, OnOff.On, products, true)).Single(c => c.Title == T.CheckAntivirus);
        Assert.Equal(expected, check.State);
        if (expected == CheckState.Unknown) Assert.Equal(T.CouldNotRead, check.Summary);
    }

    /// <summary>STA-02 (inbox 111).</summary>
    [Theory]
    [InlineData(true, CheckState.Fine)]
    [InlineData(false, CheckState.Attention)]
    [InlineData(null, CheckState.Unknown)]
    public void A_firewall_that_is_off_is_never_fine(bool? on, CheckState expected) =>
        Assert.Equal(expected, StatusEvaluator.Security(T, new SecurityFacts(true, "2.0", true, OnOff.On, [], on)).Single(c => c.Title == T.CheckFirewall).State);

    /// <summary>STA-01, STA-03 (inbox 111).</summary>
    [Theory]
    [InlineData(DiskHealth.Healthy, CheckState.Fine)]
    [InlineData(DiskHealth.Warning, CheckState.Attention)]
    [InlineData(DiskHealth.Unhealthy, CheckState.Problem)]
    [InlineData(DiskHealth.Unknown, CheckState.Unknown)]
    public void A_disk_whose_health_is_not_known_is_never_called_healthy(DiskHealth health, CheckState expected) =>
        Assert.Equal(expected, StatusEvaluator.Hardware(T, new HardwareFacts([new DiskFacts("Disk 0", "SSD", health)], null, [])).First().State);

    [Fact]
    public void Long_uptime_old_updates_and_a_waiting_restart_are_worth_a_look()
    {
        var u = new UpdateFacts(Now.AddDays(-60), true, TimeSpan.FromDays(12));
        var checks = StatusEvaluator.Updates(T, u, Win("25H2"), Now).ToList();
        Assert.All(checks.Skip(1), c => Assert.Equal(CheckState.Attention, c.State));
    }

    [Fact]
    public void Worn_battery_failing_disk_and_device_problems()
    {
        var h = new HardwareFacts([new DiskFacts("Disk 0", "SSD", DiskHealth.Unhealthy)], new BatteryFacts(50000, 25000), [new DeviceProblem("Camera", 28)]);
        var checks = StatusEvaluator.Hardware(T, h).ToList();
        Assert.Equal(CheckState.Problem, checks[0].State);
        Assert.Equal(CheckState.Attention, checks[1].State);
        Assert.Contains("50", checks[1].Summary, StringComparison.Ordinal);
        Assert.Equal(CheckState.Attention, checks[2].State);
        Assert.Contains("Camera", checks[2].Detail, StringComparison.Ordinal);
    }

    /// <summary>Inbox 72: every fixed drive's encryption is shown, each with its own state.</summary>
    [Fact]
    public void Every_fixed_drive_shows_its_encryption()
    {
        var facts = new SecurityFacts(true, "2.0", true, OnOff.On, [], true, [new DriveEncryption("D:", OnOff.Off), new DriveEncryption("E:", OnOff.Unknown)]);
        var lines = StatusEvaluator.Security(T, facts).Where(c => c.Title.Contains("BitLocker", StringComparison.Ordinal)).ToList();
        Assert.Equal([CheckState.Fine, CheckState.Attention, CheckState.Unknown], lines.Select(l => l.State));
        Assert.EndsWith("D:", lines[1].Title, StringComparison.Ordinal);
        Assert.Contains("can read D:", lines[1].Summary, StringComparison.Ordinal);
    }

    /// <summary>Inbox 124: a label that ends with a drive ("on D:") gets no second colon, in the text and in the PDF.</summary>
    [Fact]
    public void A_drive_in_a_label_has_one_colon()
    {
        var status = StatusEvaluator.Security(T, new SecurityFacts(true, "2.0", true, OnOff.On, [], true, [new DriveEncryption("D:", OnOff.Off), new DriveEncryption("E:", OnOff.Unknown)])).ToList();
        var input = new ReportInput("0.16.0", Now, Win("25H2"), [], null, null, null, null, Status: status);
        foreach (var text in new[] { HealthReport.Build(T, input), string.Join("\n", ReportOutline.Build(T, input).AllText()) })
        {
            Assert.DoesNotContain("::", text, StringComparison.Ordinal);
            foreach (var c in status.Where(c => c.Title.EndsWith(':'))) Assert.Contains($"{c.Title} {c.Summary}", text, StringComparison.Ordinal);
            Assert.Contains($"{T.CheckTpm}: ", text, StringComparison.Ordinal); // the others keep theirs
        }
    }

    /// <summary>Review R-02 (inbox 64): a reading that failed is "not known", never "Fine" or "none recorded".</summary>
    [Fact]
    public void Failed_device_and_event_readings_are_not_known_instead_of_fine()
    {
        var h = new HardwareFacts([new DiskFacts("Disk 0", "SSD", DiskHealth.Healthy)], null, [], DevicesRead: false);
        var devices = StatusEvaluator.Hardware(T, h).Last();
        Assert.Equal(CheckState.Unknown, devices.State);
        var facts = new StatusFacts(new SecurityFacts(true, "2.0", true, OnOff.On, [], true), new UpdateFacts(Now.AddDays(-3), false, TimeSpan.FromHours(5)),
            h, JoinKind.Workgroup, null, [], Now, EventsRead: false);
        var problems = StatusPageModel.Build(T, facts, Win("25H2")).Where(c => c.Area == CheckArea.Problems).ToList();
        Assert.Equal(CheckState.Unknown, Assert.Single(problems).State);
        Assert.DoesNotContain(StatusPageModel.Build(T, facts with { EventsRead = true }, Win("25H2")), c => c.Area == CheckArea.Problems);
    }

    [Fact]
    public void Recorded_events_are_grouped_in_plain_words_with_the_error_code()
    {
        RecordedEvent E(string provider, int id, string? detail, int daysAgo = 1, bool error = true, string log = "System") =>
            new(Now.AddDays(-daysAgo), log, provider, id, error, detail);
        var events = new[]
        {
            E("Microsoft-Windows-AAD", 1098, "Error: 0x80090027 Keyset does not exist", log: RecordedProblems.AadLog),
            E("Microsoft-Windows-AAD", 1098, "Error: 0x80090027", 2, log: RecordedProblems.AadLog),
            E("Application Error", 1000, "OUTLOOK.EXE", log: "Application"),
            E("Microsoft-Windows-Kernel-Power", 41, null),
            E("Microsoft-Windows-WER-SystemErrorReporting", 1001, null, 30), // older than 14 days: left out
            E("Microsoft-Windows-Kernel-General", 12, null),                // not a problem Cetox reports
        };
        var groups = RecordedProblems.Group(events, Now);
        Assert.Equal(3, groups.Count);
        Assert.Equal(ProblemKind.UnexpectedShutdown, groups[0].Kind);
        var signIn = groups.Single(g => g.Kind == ProblemKind.SignInError);
        Assert.Equal(2, signIn.Count);
        Assert.Equal("0x80090027", signIn.ErrorCode);
        var crash = RecordedProblems.ToCheck(T, groups.Single(g => g.Kind == ProblemKind.AppCrash));
        Assert.Equal("OUTLOOK.EXE crashed once", crash.Title);
        Assert.Equal(CheckState.Fine, crash.State); // one crash is not worth a look
        Assert.Contains("0x80090027", RecordedProblems.ToCheck(T, signIn).Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Report_lists_status_but_never_the_company_name()
    {
        var checks = new List<StatusCheck>
        {
            StatusEvaluator.SignIn(T, JoinKind.Domain, "CONTOSO"),
            new(CheckArea.Updates, T.CheckRestart, CheckState.Attention, T.RestartPending),
        };
        var text = HealthReport.Build(T, new ReportInput("0.2.0", Now, Win("25H2"), [], null, null, null, null, false, checks));
        Assert.DoesNotContain("CONTOSO", text, StringComparison.Ordinal);
        Assert.Contains($"[{T.StateAttention}] {T.CheckRestart}: {T.RestartPending}", text, StringComparison.Ordinal);
        Assert.Contains(T.CheckJoin, text, StringComparison.Ordinal);
        // The summary at the top lists what needs attention before the details.
        var windowsSection = text.IndexOf(Environment.NewLine + T.WindowsHeading + Environment.NewLine, StringComparison.Ordinal);
        Assert.True(windowsSection > 0);
        Assert.True(text.IndexOf(T.ReportSummaryHeading, StringComparison.Ordinal) < windowsSection);
        Assert.True(text.IndexOf(T.RestartPending, StringComparison.Ordinal) < windowsSection);
    }

    [Fact]
    public void Network_checks_in_plain_words_and_the_vpn_name_stays_out_of_reports()
    {
        var n = new NetworkFacts(AdapterKind.WiFi, "Contoso VPN Adapter", true, TimeSpan.FromMilliseconds(900), false, InternetFailure.NoAnswer);
        var checks = NetworkEvaluator.Checks(T, n).ToList();
        Assert.Equal(CheckState.Fine, checks[0].State);
        Assert.True(checks[1].Private);
        Assert.Equal(CheckState.Attention, checks[3].State); // slow name lookup
        Assert.Equal(CheckState.Problem, checks[4].State);
        var text = HealthReport.Build(T, new ReportInput("0.2.0", Now, Win("25H2"), [], null, null, null, null, false, checks));
        Assert.DoesNotContain("Contoso", text, StringComparison.Ordinal);
        Assert.Contains(T.FailureReason(InternetFailure.NoAnswer), text, StringComparison.Ordinal);
    }

    [Fact]
    public void No_connection_and_no_name_lookup_are_problems()
    {
        var checks = NetworkEvaluator.Checks(T, new NetworkFacts(null, null, false, null, null)).ToList();
        Assert.Equal(CheckState.Problem, checks[0].State);
        Assert.Equal(CheckState.Problem, checks[3].State);
        Assert.Equal(CheckState.Unknown, checks[4].State);
    }

    [Theory]
    [InlineData("EnterpriseS", "19044")]   // Windows 10 LTSC 2021
    [InlineData("IoTEnterpriseS", "26100")] // Windows 11 IoT LTSC 2024
    public void Long_term_editions_are_not_judged_by_the_yearly_dates(string edition, string build) =>
        Assert.Equal(CheckState.Unknown, WindowsSupport.Check(T, Win(build == "19044" ? "21H2" : "24H2", build, edition), Now).State);

    [Fact]
    public void Disk_retries_are_worth_a_look_and_routine_sign_in_errors_are_ignored()
    {
        var events = new[]
        {
            new RecordedEvent(Now.AddHours(-1), "System", "disk", 153, false, null),
            new RecordedEvent(Now.AddHours(-1), RecordedProblems.AadLog, "Microsoft-Windows-AAD", 1098, true, "Error: 0xCAA20003 network"),
        };
        var groups = RecordedProblems.Group(events, Now);
        var g = Assert.Single(groups);
        Assert.Equal(ProblemKind.DiskWarning, g.Kind);
        Assert.Equal(CheckState.Attention, RecordedProblems.Severity(g));
    }

    [Fact]
    public void Three_crashes_of_one_program_are_worth_a_look()
    {
        var events = Enumerable.Range(1, 3).Select(i => new RecordedEvent(Now.AddHours(-i), "Application", "Application Error", 1000, true, "app.exe"));
        Assert.Equal(CheckState.Attention, RecordedProblems.Severity(Assert.Single(RecordedProblems.Group(events, Now))));
    }

    [Fact]
    public void Error_codes_come_whole_from_data_or_text()
    {
        Assert.Null(RecordedProblems.ErrorCode("address 0xfffff80312345678"));
        Assert.Equal("0x80090027", RecordedProblems.ErrorCode("failed with 0x80090027."));
        Assert.Equal("0x800f0922", UpdateHistory.AsCode(0x800f0922u));
        Assert.Equal("0x800f0922", UpdateHistory.AsCode(unchecked((int)0x800f0922)));
        Assert.Null(UpdateHistory.AsCode(0u));
    }

    [Theory]
    [InlineData("Security Intelligence Update for Microsoft Defender Antivirus - KB2267602 (Version 1.421.1)", false)]
    [InlineData("2026-11 Cumulative Update for Windows 11 Version 25H2 (KB5070000)", true)]
    [InlineData("Intel Corporation - Display - 31.0.101.5000", true)]
    [InlineData(null, false)]
    public void Definition_updates_do_not_count_as_windows_updates(string? title, bool counts) =>
        Assert.Equal(counts, UpdateHistory.Counts(title));

    [Fact]
    public void The_report_carries_the_error_code_and_when_for_it()
    {
        var events = new[] { new RecordedEvent(Now.AddHours(-2), "System", "Microsoft-Windows-WindowsUpdateClient", 20, true, "Intel - Display", "0x800f0922") };
        var check = RecordedProblems.ToCheck(T, Assert.Single(RecordedProblems.Group(events, Now)));
        var text = HealthReport.Build(T, new ReportInput("0.2.0", Now, Win("25H2"), [], null, null, null, null, false, [check]));
        Assert.Contains("error code 0x800f0922", text, StringComparison.Ordinal);
        Assert.Contains("Intel - Display", check.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void The_out_of_date_antivirus_is_the_one_named()
    {
        var facts = new SecurityFacts(true, "2.0", true, OnOff.On, [new AntivirusFacts("Fresh AV", true, true), new AntivirusFacts("Stale AV", true, false)], true);
        Assert.Contains("Stale AV", StatusEvaluator.Security(T, facts).Single(c => c.Title == T.CheckAntivirus).Summary, StringComparison.Ordinal);
    }

    // Requirement: STA-04
    [Fact]
    public void Disk_errors_name_the_disk_and_a_removable_one_is_only_worth_a_look()
    {
        var disks = new[] { new DiskFacts("NVMe SSD 512GB", "SSD", DiskHealth.Healthy, 0), new DiskFacts("SD Card Reader", null, DiskHealth.Unknown, 1, Removable: true) };
        var events = new[]
        {
            new RecordedEvent(Now.AddHours(-1), "System", "disk", 7, true, @"The device, \Device\Harddisk1\DR1, has a bad block."),
            new RecordedEvent(Now.AddHours(-2), "System", "disk", 7, true, @"The device, \Device\Harddisk0\DR0, has a bad block."),
        };
        var checks = RecordedProblems.Group(events, Now, disks).Select(g => RecordedProblems.ToCheck(T, g)).ToList();
        Assert.Contains(checks, c => c.State == CheckState.Problem && c.Title.EndsWith("on NVMe SSD 512GB", StringComparison.Ordinal));
        Assert.Contains(checks, c => c.State == CheckState.Attention && c.Title.EndsWith("on SD Card Reader", StringComparison.Ordinal));
    }

    [Fact]
    public void Disk_errors_of_a_disk_not_connected_now_are_only_worth_a_look()
    {
        var disks = new[] { new DiskFacts("NVMe SSD", "SSD", DiskHealth.Healthy, 0) };
        var events = new[] { new RecordedEvent(Now.AddHours(-1), "System", "disk", 7, true, @"The device, \Device\Harddisk2\DR2, has a bad block.") };
        var g = Assert.Single(RecordedProblems.Group(events, Now, disks));
        Assert.Equal(ProblemKind.DiskWarning, g.Kind);
    }

    // Requirement: STA-04
    [Fact]
    public void A_store_app_update_that_failed_is_minor_and_named_without_its_store_id()
    {
        var events = new[] { new RecordedEvent(Now.AddHours(-1), "System", "Microsoft-Windows-WindowsUpdateClient", 20, true, "9NMPJ99VJBWV-Microsoft.YourPhone", "0x80073d02") };
        var check = RecordedProblems.ToCheck(T, Assert.Single(RecordedProblems.Group(events, Now)));
        Assert.Equal(CheckState.Fine, check.State);
        Assert.Equal("A Store app update failed once: Microsoft.YourPhone", check.Title);
    }

    // Requirement: STA-05
    [Fact]
    public void Restart_advice_only_when_the_uptime_is_long()
    {
        var shortUp = StatusEvaluator.Updates(T, new UpdateFacts(Now, false, TimeSpan.FromDays(2.9)), Win("25H2"), Now).Last();
        var longUp = StatusEvaluator.Updates(T, new UpdateFacts(Now, false, TimeSpan.FromDays(9)), Win("25H2"), Now).Last();
        Assert.DoesNotContain(T.UptimeAdvice, shortUp.Summary, StringComparison.Ordinal);
        Assert.Contains(T.UptimeAdvice, longUp.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Overview_gets_one_status_card_led_by_the_worst_line()
    {
        var checks = new List<StatusCheck>
        {
            new(CheckArea.Updates, "Restart waiting", CheckState.Attention, "x"),
            new(CheckArea.Hardware, "Disk: Disk 0", CheckState.Problem, "failing"),
        };
        var f = Findings.Build(T, [], null, checks);
        var card = Assert.Single(f);
        Assert.Equal(FindingLevel.Problem, card.Level);
        Assert.Equal(FindingTarget.Status, card.Target);
        Assert.Equal("Windows status: 1 problem, 1 worth a look", card.Title);
        Assert.StartsWith("Disk: Disk 0", card.Detail, StringComparison.Ordinal);
    }
}
