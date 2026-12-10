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
        Assert.True(text.IndexOf(T.ReportSummaryHeading, StringComparison.Ordinal) < text.IndexOf(T.WindowsHeading, StringComparison.Ordinal));
        Assert.True(text.IndexOf(T.RestartPending, StringComparison.Ordinal) < text.IndexOf(T.WindowsHeading, StringComparison.Ordinal));
    }

    [Fact]
    public void Network_checks_in_plain_words_and_the_vpn_name_stays_out_of_reports()
    {
        var n = new NetworkFacts("Wi-Fi", "Contoso VPN Adapter", true, TimeSpan.FromMilliseconds(900), false, "no answer within 8 seconds");
        var checks = NetworkEvaluator.Checks(T, n).ToList();
        Assert.Equal(CheckState.Fine, checks[0].State);
        Assert.True(checks[1].Private);
        Assert.Equal(CheckState.Attention, checks[3].State); // slow name lookup
        Assert.Equal(CheckState.Problem, checks[4].State);
        var text = HealthReport.Build(T, new ReportInput("0.2.0", Now, Win("25H2"), [], null, null, null, null, false, checks));
        Assert.DoesNotContain("Contoso", text, StringComparison.Ordinal);
        Assert.Contains("no answer within 8 seconds", text, StringComparison.Ordinal);
    }

    [Fact]
    public void No_connection_and_no_name_lookup_are_problems()
    {
        var checks = NetworkEvaluator.Checks(T, new NetworkFacts(null, null, false, null, null, null)).ToList();
        Assert.Equal(CheckState.Problem, checks[0].State);
        Assert.Equal(CheckState.Problem, checks[3].State);
        Assert.Equal(CheckState.Unknown, checks[4].State);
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
