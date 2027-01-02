using Cetox.Core.Reports;

namespace Cetox.Core.Status;

/// <summary>How a check came out. Each state is always shown with an icon and a word, never colour alone (D-031).</summary>
public enum CheckState { Fine, Attention, Problem, Unknown }

public enum CheckArea { Security, Updates, Hardware, SignIn, Problems, Network }

/// <summary>One line on the Windows status page: what was checked, how it came out, and one plain sentence.</summary>
/// <summary><see cref="Private"/>: the summary names the company (domain or organisation), so reports leave it out (P-002).
/// <see cref="ReportNote"/>: extra facts for IT in the report (when, error code), never names.</summary>
public sealed record StatusCheck(CheckArea Area, string Title, CheckState State, string Summary, string? Detail = null, bool Private = false,
    string? ReportNote = null);

// Raw facts read from Windows (Cetox.Windows fills them). Null always means "could not be read", never "no".

public enum OnOff { On, Off, Unknown }

public sealed record AntivirusFacts(string Name, bool? Enabled, bool? UpToDate);

public sealed record SecurityFacts(
    bool? TpmPresent, string? TpmVersion, bool? SecureBoot, OnOff BitLockerSystemDrive,
    IReadOnlyList<AntivirusFacts> Antivirus, bool? FirewallAllProfilesOn, IReadOnlyList<DriveEncryption>? OtherDrives = null, string WindowsDrive = "C:");

/// <summary>BitLocker on one of the other fixed drives (inbox 72: every fixed drive is shown, not only C:).</summary>
public sealed record DriveEncryption(string Drive, OnOff State);

public sealed record UpdateFacts(DateTimeOffset? LastInstalled, bool? RestartPending, TimeSpan Uptime);

public enum DiskHealth { Healthy, Warning, Unhealthy, Unknown }

/// <summary><see cref="Number"/> is the disk number Windows uses in messages ("Harddisk1"); removable = USB or SD.</summary>
public sealed record DiskFacts(string Name, string? MediaType, DiskHealth Health, int? Number = null, bool Removable = false);

public sealed record BatteryFacts(long DesignCapacity, long FullChargeCapacity);

public sealed record DeviceProblem(string Name, int ErrorCode, string? Kind = null);

public enum JoinKind { Workgroup, Domain, EntraId, EntraRegistered, Unknown }

/// <param name="DevicesRead">False when Device Manager's list could not be read: then "not known", never "Fine" (R-02).</param>
public sealed record HardwareFacts(IReadOnlyList<DiskFacts> Disks, BatteryFacts? Battery, IReadOnlyList<DeviceProblem> Devices, bool DevicesRead = true);

/// <summary>Turns facts into the lines of the Windows status page. Pure: tested without Windows.</summary>
public static class StatusEvaluator
{
    /// <summary>A PC that has not restarted for this long is worth a restart (updates finish, memory is cleared).</summary>
    public static readonly TimeSpan LongUptime = TimeSpan.FromDays(7);

    /// <summary>No update installed for this long is worth a look (Windows ships security updates every month).</summary>
    public static readonly TimeSpan UpdatesStale = TimeSpan.FromDays(45);

    /// <summary>A battery holding less than this share of its design capacity is worn (common service threshold).</summary>
    public const double BatteryWornBelow = 0.6;

    public static IEnumerable<StatusCheck> Security(TextSet t, SecurityFacts s)
    {
        string Named(AntivirusFacts a) => string.IsNullOrWhiteSpace(a.Name) ? t.AntivirusNoName : a.Name;
        yield return s.TpmPresent switch
        {
            true => new(CheckArea.Security, t.CheckTpm, CheckState.Fine, t.TpmPresent(s.TpmVersion ?? t.Unknown)),
            false => new(CheckArea.Security, t.CheckTpm, CheckState.Attention, t.TpmMissing),
            null => new(CheckArea.Security, t.CheckTpm, CheckState.Unknown, t.CouldNotRead),
        };
        yield return s.SecureBoot switch
        {
            true => new(CheckArea.Security, t.CheckSecureBoot, CheckState.Fine, t.SecureBootOn),
            false => new(CheckArea.Security, t.CheckSecureBoot, CheckState.Attention, t.SecureBootOff),
            null => new(CheckArea.Security, t.CheckSecureBoot, CheckState.Unknown, t.CouldNotRead),
        };
        foreach (var d in (s.OtherDrives ?? []).Prepend(new DriveEncryption(s.WindowsDrive, s.BitLockerSystemDrive)))
            yield return d.State switch
            {
                OnOff.On => new(CheckArea.Security, t.CheckBitLocker(d.Drive), CheckState.Fine, t.BitLockerOn(d.Drive)),
                OnOff.Off => new(CheckArea.Security, t.CheckBitLocker(d.Drive), CheckState.Attention, t.BitLockerOff(d.Drive)),
                _ => new(CheckArea.Security, t.CheckBitLocker(d.Drive), CheckState.Unknown, t.CouldNotRead),
            };
        var active = s.Antivirus.Where(a => a.Enabled == true).ToList();
        if (s.Antivirus.Count == 0) yield return new(CheckArea.Security, t.CheckAntivirus, CheckState.Unknown, t.CouldNotRead);
        // Not known is neither fine nor a problem (STA-01): a product whose state cannot be read may be the one that is on.
        else if (active.Count == 0 && s.Antivirus.Any(a => a.Enabled is null)) yield return new(CheckArea.Security, t.CheckAntivirus, CheckState.Unknown, t.CouldNotRead);
        else if (active.Count == 0) yield return new(CheckArea.Security, t.CheckAntivirus, CheckState.Problem, t.AntivirusOff);
        else if (active.Any(a => a.UpToDate == false)) yield return new(CheckArea.Security, t.CheckAntivirus, CheckState.Attention, t.AntivirusOutOfDate(Named(active.First(a => a.UpToDate == false))));
        else if (active.All(a => a.UpToDate is null)) yield return new(CheckArea.Security, t.CheckAntivirus, CheckState.Unknown, t.CouldNotRead);
        else yield return new(CheckArea.Security, t.CheckAntivirus, CheckState.Fine, t.AntivirusOn(string.Join(", ", active.Select(Named))));
        yield return s.FirewallAllProfilesOn switch
        {
            true => new(CheckArea.Security, t.CheckFirewall, CheckState.Fine, t.FirewallOn),
            false => new(CheckArea.Security, t.CheckFirewall, CheckState.Attention, t.FirewallOff),
            null => new(CheckArea.Security, t.CheckFirewall, CheckState.Unknown, t.CouldNotRead),
        };
    }

    public static IEnumerable<StatusCheck> Updates(TextSet t, UpdateFacts u, WindowsFacts w, DateTimeOffset now)
    {
        yield return WindowsSupport.Check(t, w, now);
        if (u.LastInstalled is { } last)
        {
            var days = (int)(now - last).TotalDays;
            yield return new(CheckArea.Updates, t.CheckLastUpdate, now - last > UpdatesStale ? CheckState.Attention : CheckState.Fine, t.LastUpdate(last, days));
        }
        else yield return new(CheckArea.Updates, t.CheckLastUpdate, CheckState.Unknown, t.CouldNotRead);
        yield return u.RestartPending switch
        {
            true => new(CheckArea.Updates, t.CheckRestart, CheckState.Attention, t.RestartPending),
            false => new(CheckArea.Updates, t.CheckRestart, CheckState.Fine, t.NoRestartPending),
            null => new(CheckArea.Updates, t.CheckRestart, CheckState.Unknown, t.CouldNotRead),
        };
        var longUptime = u.Uptime > LongUptime;
        yield return new(CheckArea.Updates, t.CheckUptime, longUptime ? CheckState.Attention : CheckState.Fine,
            t.Uptime((int)u.Uptime.TotalDays, u.Uptime.Hours) + (longUptime ? " " + t.UptimeAdvice : "")); // advice only when it applies
    }

    public static IEnumerable<StatusCheck> Hardware(TextSet t, HardwareFacts h)
    {
        if (h.Disks.Count == 0) yield return new(CheckArea.Hardware, t.CheckDisks, CheckState.Unknown, t.CouldNotRead);
        foreach (var d in h.Disks)
        {
            var called = string.IsNullOrWhiteSpace(d.Name) ? t.DiskNoName : d.Name;
            var name = d.MediaType is null ? called : $"{called} ({d.MediaType})";
            yield return d.Health switch
            {
                DiskHealth.Healthy => new(CheckArea.Hardware, t.CheckDisk(name), CheckState.Fine, t.DiskHealthy),
                DiskHealth.Warning => new(CheckArea.Hardware, t.CheckDisk(name), CheckState.Attention, t.DiskWarning),
                DiskHealth.Unhealthy => new(CheckArea.Hardware, t.CheckDisk(name), CheckState.Problem, t.DiskUnhealthy),
                _ => new(CheckArea.Hardware, t.CheckDisk(name), CheckState.Unknown, t.CouldNotRead),
            };
        }
        if (h.Battery is { DesignCapacity: > 0 } b)
        {
            var share = (double)b.FullChargeCapacity / b.DesignCapacity;
            yield return new(CheckArea.Hardware, t.CheckBattery, share < BatteryWornBelow ? CheckState.Attention : CheckState.Fine,
                t.BatteryHolds(Math.Min(share, 1.0)));
        }
        yield return !h.DevicesRead ? new(CheckArea.Hardware, t.CheckDevices, CheckState.Unknown, t.CouldNotRead)
            : h.Devices.Count == 0
            ? new(CheckArea.Hardware, t.CheckDevices, CheckState.Fine, t.DevicesFine)
            : new(CheckArea.Hardware, t.CheckDevices, CheckState.Attention, t.DevicesWithProblems(h.Devices.Count),
                string.Join(Environment.NewLine, h.Devices.Select(d => t.DeviceProblemLine(string.IsNullOrWhiteSpace(d.Name) ? t.DeviceNoName(d.Kind) : d.Name, d.ErrorCode))));
    }

    public static StatusCheck SignIn(TextSet t, JoinKind join, string? domain) => join switch
    {
        JoinKind.Domain => new(CheckArea.SignIn, t.CheckJoin, CheckState.Fine, t.JoinedDomain(domain ?? t.Unknown), Private: true),
        JoinKind.EntraId => new(CheckArea.SignIn, t.CheckJoin, CheckState.Fine, t.JoinedEntra(domain ?? t.Unknown), Private: true),
        JoinKind.EntraRegistered => new(CheckArea.SignIn, t.CheckJoin, CheckState.Fine, t.RegisteredEntra(domain ?? t.Unknown), Private: true),
        JoinKind.Workgroup => new(CheckArea.SignIn, t.CheckJoin, CheckState.Fine, t.NotJoined),
        _ => new(CheckArea.SignIn, t.CheckJoin, CheckState.Unknown, t.CouldNotRead),
    };
}

/// <summary>When Microsoft stops updating each Windows 11 version. Source: Microsoft's Windows 11 release information
/// (learn.microsoft.com/windows/release-health), checked 2026-12-10. Versions not listed are reported as unknown,
/// never as unsupported.</summary>
public static class WindowsSupport
{
    private static readonly Dictionary<string, (DateOnly HomePro, DateOnly Enterprise)> Windows11 = new(StringComparer.OrdinalIgnoreCase)
    {
        ["21H2"] = (new(2023, 10, 10), new(2024, 10, 8)),
        ["22H2"] = (new(2024, 10, 8), new(2025, 10, 14)),
        ["23H2"] = (new(2025, 11, 11), new(2026, 11, 10)),
        ["24H2"] = (new(2026, 10, 13), new(2027, 10, 12)),
        ["25H2"] = (new(2027, 10, 12), new(2028, 10, 10)),
    };

    /// <summary>Windows 10 22H2, the last Windows 10 version: updates ended on this day (paid extended updates aside).</summary>
    public static readonly DateOnly Windows10End = new(2025, 10, 14);

    /// <summary>Warn this long before the end.</summary>
    public static readonly TimeSpan WarnBefore = TimeSpan.FromDays(60);

    public static bool IsEnterpriseLike(string? editionId) =>
        editionId is not null && (editionId.StartsWith("Enterprise", StringComparison.OrdinalIgnoreCase)
            || editionId.StartsWith("Education", StringComparison.OrdinalIgnoreCase)
            || editionId.StartsWith("IoTEnterprise", StringComparison.OrdinalIgnoreCase));

    /// <summary>Windows Server has its own (longer) support dates, which Cetox does not track.</summary>
    public static bool IsServer(WindowsFacts w) =>
        (w.EditionId?.StartsWith("Server", StringComparison.OrdinalIgnoreCase) ?? false)
        || (w.ProductName?.Contains("Server", StringComparison.OrdinalIgnoreCase) ?? false);

    /// <summary>Long-term (LTSC) editions ("EnterpriseS", "IoTEnterpriseS") have their own, much longer dates.</summary>
    public static bool IsLtsc(WindowsFacts w) => w.EditionId?.EndsWith('S') == true
        && (w.EditionId.StartsWith("Enterprise", StringComparison.OrdinalIgnoreCase) || w.EditionId.StartsWith("IoTEnterprise", StringComparison.OrdinalIgnoreCase));

    public static DateOnly? EndOfUpdates(WindowsFacts w)
    {
        if (!int.TryParse(w.Build, out var build) || w.DisplayVersion is null || IsServer(w) || IsLtsc(w)) return null;
        if (build < 22000) return Windows10End;
        return Windows11.TryGetValue(w.DisplayVersion, out var dates) ? (IsEnterpriseLike(w.EditionId) ? dates.Enterprise : dates.HomePro) : null;
    }

    public static StatusCheck Check(TextSet t, WindowsFacts w, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.Date);
        return EndOfUpdates(w) switch
        {
            null => new(CheckArea.Updates, t.CheckSupport, CheckState.Unknown, t.SupportUnknown(w.DisplayVersion ?? t.Unknown)),
            { } end when end < today => new(CheckArea.Updates, t.CheckSupport, CheckState.Problem, t.SupportEnded(end)),
            { } end when end.ToDateTime(TimeOnly.MinValue) - today.ToDateTime(TimeOnly.MinValue) <= WarnBefore
                => new(CheckArea.Updates, t.CheckSupport, CheckState.Attention, t.SupportEndsSoon(end)),
            { } end => new(CheckArea.Updates, t.CheckSupport, CheckState.Fine, t.SupportUntil(end)),
        };
    }
}

/// <summary>All facts of one reading of the Windows status page.</summary>
public sealed record StatusFacts(
    SecurityFacts Security, UpdateFacts Updates, HardwareFacts Hardware, JoinKind Join, string? JoinName,
    IReadOnlyList<RecordedEvent> Events, DateTimeOffset ReadAt, bool EventsRead = true);

public static class StatusPageModel
{
    /// <summary>Every line of the page, area by area, in reading order.</summary>
    public static IReadOnlyList<StatusCheck> Build(TextSet t, StatusFacts f, WindowsFacts windows)
    {
        var list = new List<StatusCheck>();
        list.AddRange(StatusEvaluator.Security(t, f.Security));
        list.AddRange(StatusEvaluator.Updates(t, f.Updates, windows, f.ReadAt));
        list.AddRange(StatusEvaluator.Hardware(t, f.Hardware));
        list.Add(StatusEvaluator.SignIn(t, f.Join, f.JoinName));
        list.AddRange(RecordedProblems.Group(f.Events, f.ReadAt, f.Hardware.Disks).Select(g => RecordedProblems.ToCheck(t, g)));
        // A record that could not be read is "not known", never "none of the problems" (review R-02, inbox 64).
        if (!f.EventsRead) list.Add(new StatusCheck(CheckArea.Problems, t.CheckRecordedProblems, CheckState.Unknown, t.CouldNotRead));
        return list;
    }

    public static (int Attention, int Problems) Count(IEnumerable<StatusCheck> checks)
    {
        var all = checks.ToList();
        return (all.Count(c => c.State == CheckState.Attention), all.Count(c => c.State == CheckState.Problem));
    }
}

/// <summary>Read only when the user presses "Check network" (opt-in: it contacts the internet).</summary>
public enum AdapterKind { WiFi, Ethernet, Mobile, Other }

/// <summary>Why the internet test failed, as a fixed reason: raw error messages can hold the company's proxy name.</summary>
public enum InternetFailure { NoAnswer, CannotConnect, FilteredOrLoginPage, Other }

public sealed record NetworkFacts(AdapterKind? ActiveAdapter, string? Vpn, bool? UsesProxy, TimeSpan? DnsTime, bool? InternetReached,
    InternetFailure? Failure = null);

public static class NetworkEvaluator
{
    /// <summary>Name lookups slower than this make every web page start slowly.</summary>
    public static readonly TimeSpan SlowDns = TimeSpan.FromMilliseconds(500);

    public static IEnumerable<StatusCheck> Checks(TextSet t, NetworkFacts n)
    {
        yield return n.ActiveAdapter is { } a
            ? new(CheckArea.Network, t.CheckAdapter, CheckState.Fine, t.AdapterUp(t.AdapterName(a)))
            : new(CheckArea.Network, t.CheckAdapter, CheckState.Problem, t.NoAdapter);
        yield return new(CheckArea.Network, t.CheckVpn, CheckState.Fine, n.Vpn is { } v ? t.VpnOn(v) : t.VpnOff, Private: n.Vpn is not null);
        yield return n.UsesProxy switch
        {
            true => new(CheckArea.Network, t.CheckProxy, CheckState.Fine, t.ProxyOn),
            false => new(CheckArea.Network, t.CheckProxy, CheckState.Fine, t.ProxyOff),
            null => new(CheckArea.Network, t.CheckProxy, CheckState.Unknown, t.CouldNotRead),
        };
        yield return n.DnsTime switch
        {
            null => new(CheckArea.Network, t.CheckDns, CheckState.Problem, t.DnsFailed),
            { } d when d > SlowDns => new(CheckArea.Network, t.CheckDns, CheckState.Attention, t.DnsSlow((int)d.TotalMilliseconds)),
            { } d => new(CheckArea.Network, t.CheckDns, CheckState.Fine, t.DnsFine((int)d.TotalMilliseconds)),
        };
        yield return n.InternetReached switch
        {
            true => new(CheckArea.Network, t.CheckInternet, CheckState.Fine, t.InternetFine),
            false => new(CheckArea.Network, t.CheckInternet, CheckState.Problem, t.InternetFailed(t.FailureReason(n.Failure ?? InternetFailure.Other))),
            null => new(CheckArea.Network, t.CheckInternet, CheckState.Unknown, t.CouldNotRead),
        };
    }
}

/// <summary>Which Windows Update history entries count for "last update installed".</summary>
public static partial class UpdateHistory
{
    /// <summary>Defender definition updates install several times a day; counting them would hide months of failed
    /// Windows updates (review 0.2, finding 1).</summary>
    public static bool Counts(string? title) =>
        title is not null
        && !title.Contains("KB2267602", StringComparison.OrdinalIgnoreCase) // definitions, in every language
        && !title.Contains("KB4052623", StringComparison.OrdinalIgnoreCase) // the antivirus platform (second review R-17)
        && !RecordedProblems.IsStoreApp(title)
        && !title.Contains("Security Intelligence", StringComparison.OrdinalIgnoreCase)
        && !title.Contains("Definition Update", StringComparison.OrdinalIgnoreCase)
        && !title.Contains("Antimalware Platform", StringComparison.OrdinalIgnoreCase);

    /// <summary>The day a hot fix was installed, from Windows' own list (review R-15): "12/9/2026" month first, as Windows writes it;
    /// day first when it cannot be a month or stands with dots; "2026-12-09"; "20261209"; or a raw file time. A day later
    /// than today or anything else is not believed: null.</summary>
    public static DateTime? InstalledOn(string? text, DateTime now)
    {
        const System.Globalization.DateTimeStyles local = System.Globalization.DateTimeStyles.AssumeLocal;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        DateTime? day = null;
        if (DateTime.TryParseExact(text, ["M/d/yyyy", "yyyy-M-d", "yyyyMMdd", "d.M.yyyy"], inv, local, out var known)
            || DateTime.TryParseExact(text, "d/M/yyyy", inv, local, out known)) day = known;
        else if (text.Length == 16 && long.TryParse(text, System.Globalization.NumberStyles.AllowHexSpecifier, inv, out var ticks) && ticks > 0 && ticks < DateTime.MaxValue.ToFileTimeUtc())
            day = DateTime.FromFileTimeUtc(ticks).ToLocalTime().Date;
        return day <= now ? day : null;
    }

    /// <summary>An error code as Windows shows it ("0x800f0922") from a number or text found in an event's data.</summary>
    public static string? AsCode(object? value) => value switch
    {
        uint u when u != 0 => $"0x{u:x8}",
        int i when i != 0 => $"0x{(uint)i:x8}",
        string s => RecordedProblems.ErrorCode(s),
        _ => null,
    };
}
