using System.Diagnostics.Eventing.Reader;
using System.Management;
using System.Runtime.InteropServices;
using Cetox.Core.Status;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Reads the facts behind the Windows status page, all without admin rights and without changing anything (FR-05,
/// FR-06, FR-19, FR-20). Every reader catches its own failures and answers "not known" (null), so one blocked source
/// never hides the others.
/// </summary>
public static class StatusProbe
{
    /// <summary>A reader that has not answered after this long counts as "not known", so one stuck source (a broken
    /// WMI, a hanging Windows Update service) never holds up the page (review 0.2, finding 5).</summary>
    public static readonly TimeSpan ReaderLimit = TimeSpan.FromSeconds(20);

    /// <summary>Everything for the status page: the readers run side by side, off the window's thread.</summary>
    public static async Task<StatusFacts> ReadAllAsync()
    {
        var security = Limited(ReadSecurity, new SecurityFacts(null, null, null, OnOff.Unknown, [], null, WindowsDrive: Encryption.WindowsDrive));
        var updates = Limited(ReadUpdates, new UpdateFacts(null, null, TimeSpan.FromMilliseconds(Environment.TickCount64)));
        var hardware = Limited(ReadHardware, new HardwareFacts([], null, [], DevicesRead: false));
        var join = Limited(ReadJoin, (JoinKind.Unknown, (string?)null));
        var events = Limited(ReadRecordedEventsChecked, ((IReadOnlyList<RecordedEvent>)[], false)); // R-02: a failed reading is not "none"
        await Task.WhenAll(security, updates, hardware, join, events).ConfigureAwait(false);
        return new StatusFacts(security.Result, updates.Result, hardware.Result, join.Result.Item1, join.Result.Item2, events.Result.Item1, DateTimeOffset.Now,
            EventsRead: events.Result.Item2);
    }

    private static readonly LimitedReaders Readers = new(ReaderLimit);

    private static Task<T> Limited<T>(Func<T> read, T unknown, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(read))] string name = "") =>
        Readers.Read(name, read, unknown);

    // ---------- Security ----------

    /// <summary>Each part on its own (review R-11): an odd error in one leaves the other lines.</summary>
    public static SecurityFacts ReadSecurity()
    {
        var (tpm, version) = LimitedReaders.Part("tpm", () => (TpmPresent(out var v), v), ((bool?)null, (string?)null));
        return new(tpm, version, LimitedReaders.Part("secure boot", SecureBoot, null), LimitedReaders.Part("bitlocker", () => BitLocker(Encryption.WindowsDrive), OnOff.Unknown),
            LimitedReaders.Part("antivirus", Antivirus, []), LimitedReaders.Part("firewall", Firewall, null),
            LimitedReaders.Part("other drives", Encryption.OtherDrives, []), Encryption.WindowsDrive);
    }

    private static bool? TpmPresent(out string? version)
    {
        version = null;
        try
        {
            var info = new TpmDeviceInfo { StructVersion = 1 };
            var result = Tbsi_GetDeviceInfo((uint)Marshal.SizeOf<TpmDeviceInfo>(), ref info);
            if (result == TbsTpmNotFound) return false;
            if (result != 0) return null;
            version = info.TpmVersion switch { 1 => "1.2", 2 => "2.0", _ => null };
            return true;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    private static bool? SecureBoot()
    {
        using var key = OpenLocal(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
        return key?.GetValue("UEFISecureBootEnabled") is int on ? on == 1 : null;
    }

    /// <summary>BitLocker state as Explorer shows it (<see cref="Encryption.BitLocker"/>).</summary>
    public static OnOff BitLocker(string drive) => Encryption.BitLocker(drive);

    /// <summary>Antivirus products as Windows Security Center knows them (not present on Windows Server).</summary>
    private static IReadOnlyList<AntivirusFacts> Antivirus()
    {
        var list = new List<AntivirusFacts>();
        foreach (var o in Query(@"root\SecurityCenter2", "SELECT displayName, productState FROM AntiVirusProduct"))
        {
            var name = o["displayName"] as string ?? "?";
            if (o["productState"] is not uint state) { list.Add(new(name, null, null)); continue; }
            var running = (state >> 8) & 0xFF;
            list.Add(new(name, running is 0x10 or 0x11, (state & 0xFF) == 0));
        }
        return list;
    }

    /// <summary>True when another firewall product is on (it turns Windows Firewall off on purpose).</summary>
    private static bool OtherFirewallOn() =>
        Query(@"root\SecurityCenter2", "SELECT productState FROM FirewallProduct")
            .Any(o => o["productState"] is uint state && ((state >> 8) & 0xFF) is 0x10 or 0x11);

    private static bool? Firewall()
    {
        bool? all = true;
        foreach (var profile in new[] { "DomainProfile", "StandardProfile", "PublicProfile" })
        {
            // A company policy wins over the local setting.
            using var policy = OpenLocal($@"SOFTWARE\Policies\Microsoft\WindowsFirewall\{profile}");
            using var local = OpenLocal($@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\{profile}");
            var value = policy?.GetValue("EnableFirewall") ?? local?.GetValue("EnableFirewall");
            if (value is not int on) return null;
            if (on == 0) all = false;
        }
        return all == false && OtherFirewallOn() ? true : all;
    }

    // ---------- Updates ----------

    public static UpdateFacts ReadUpdates() => new(LastUpdateInstalled(), RestartPending(), TimeSpan.FromMilliseconds(Environment.TickCount64));

    /// <summary>Newest successful install in the Windows Update history; falls back to the installed hot-fix list.</summary>
    private static DateTimeOffset? LastUpdateInstalled()
    {
        try
        {
            var type = Type.GetTypeFromProgID("Microsoft.Update.Session");
            if (type is not null)
            {
                dynamic session = Activator.CreateInstance(type)!;
                try
                {
                    dynamic searcher = session.CreateUpdateSearcher();
                    int count = searcher.GetTotalHistoryCount();
                    if (count > 0)
                    {
                        dynamic history = searcher.QueryHistory(0, Math.Min(count, 400));
                        DateTimeOffset? newest = null;
                        for (var i = 0; i < (int)history.Count; i++)
                        {
                            dynamic entry = history.Item(i);
                            if ((int)entry.Operation != 1 || (int)entry.ResultCode != 2) continue; // install, succeeded
                            if (!UpdateHistory.Counts(entry.Title as string)) continue;          // not a definition update
                            var when = new DateTimeOffset(DateTime.SpecifyKind((DateTime)entry.Date, DateTimeKind.Utc));
                            if (newest is null || when > newest) newest = when;
                        }
                        if (newest is not null) return newest;
                    }
                }
                finally
                {
                    Marshal.FinalReleaseComObject(session);
                }
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or UnauthorizedAccessException)
        {
        }
        DateTimeOffset? qfe = null;
        foreach (var o in Query(@"root\cimv2", "SELECT InstalledOn FROM Win32_QuickFixEngineering"))
            if (UpdateHistory.InstalledOn(o["InstalledOn"] as string, DateTime.Now) is { } d && (qfe is null || d > qfe)) qfe = d;
        return qfe;
    }

    private static bool? RestartPending()
    {
        try
        {
            using var wu = OpenLocal(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
            using var cbs = OpenLocal(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");
            return wu is not null || cbs is not null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // ---------- Disks, battery, devices ----------

    public static HardwareFacts ReadHardware()
    {
        var devices = Devices();
        return new(Disks(), BatteryReader.Read(), devices ?? [], DevicesRead: devices is not null);
    }

    private static IReadOnlyList<DiskFacts> Disks()
    {
        var list = new List<DiskFacts>();
        foreach (var o in Query(@"root\Microsoft\Windows\Storage", "SELECT DeviceId, FriendlyName, MediaType, HealthStatus, BusType FROM MSFT_PhysicalDisk"))
        {
            var number = int.TryParse(o["DeviceId"] as string, out var n) ? n : (int?)null;
            var removable = o["BusType"] is ushort bus && bus is 7 or 12 or 13; // USB, SD, MMC
            var media = o["MediaType"] is ushort m ? m switch { 3 => "HDD", 4 => "SSD", 5 => "SCM", _ => null } : null;
            var health = o["HealthStatus"] is ushort h ? h switch { 0 => DiskHealth.Healthy, 1 => DiskHealth.Warning, 2 => DiskHealth.Unhealthy, _ => DiskHealth.Unknown } : DiskHealth.Unknown;
            list.Add(new(o["FriendlyName"] as string ?? "?", media, health, number, removable));
        }
        return list;
    }

    /// <summary>The built-in drives for the hardware advice (HWA-03): letters, type, health and free space. Null when Windows
    /// did not answer in time.</summary>
    public static async Task<IReadOnlyList<Cetox.Core.Hardware.DriveForAdvice>?> ReadDrivesForAdviceAsync() =>
        await Limited<IReadOnlyList<Cetox.Core.Hardware.DriveForAdvice>?>(() =>
        {
            var windows = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))?.TrimEnd('\\') ?? "C:";
            var letters = WindowsProbe.ReadDrives().Where(d => LocalDisk.Holds(d.Name + "\\")).ToList(); // no network or substituted letter
            return Cetox.Core.Hardware.HardwareAdvisor.Drives(Cetox.Core.Texts.Current, letters, Disks(), DiskOfLetter(), windows);
        }, null).ConfigureAwait(false);

    /// <summary>Drive letter to disk number, read from Windows' own list of which letter lies on which partition.</summary>
    private static Dictionary<string, int> DiskOfLetter()
    {
        var disks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in Query(@"root\cimv2", "SELECT Antecedent, Dependent FROM Win32_LogicalDiskToPartition"))
        {
            // ...Win32_DiskPartition.DeviceID="Disk #0, Partition #1"  and  ...Win32_LogicalDisk.DeviceID="C:"
            var disk = System.Text.RegularExpressions.Regex.Match(o["Antecedent"] as string ?? "", @"#(\d{1,4}),");
            var letter = System.Text.RegularExpressions.Regex.Match(o["Dependent"] as string ?? "", "\"([A-Za-z]:)\"");
            if (disk.Success && letter.Success) disks.TryAdd(letter.Groups[1].Value.ToUpperInvariant(), int.Parse(disk.Groups[1].ValueSpan, System.Globalization.CultureInfo.InvariantCulture));
        }
        return disks;
    }

    /// <summary>Devices Device Manager marks with a problem. Code 22 (turned off on purpose) and 45 (not plugged in
    /// now) are normal and left out.</summary>
    private static IReadOnlyList<DeviceProblem>? Devices()
    {
        var list = new List<DeviceProblem>();
        if (QueryOrNull(@"root\cimv2", "SELECT Name, PNPClass, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0") is not { } found)
            return null; // not read: "not known" (R-02)
        foreach (var o in found)
            if (o["ConfigManagerErrorCode"] is uint code && code is not 22 and not 45)
                list.Add(new(o["Name"] as string ?? "", (int)code, o["PNPClass"] as string));
        return list;
    }

    // ---------- Sign-in ----------

    /// <summary>How the PC is joined. The name (domain or organisation) is for the screen only; reports leave it out.</summary>
    public static (JoinKind Kind, string? Name) ReadJoin()
    {
        try
        {
            if (NetGetAadJoinInformation(null, out var info) == 0 && info != IntPtr.Zero)
            {
                try
                {
                    var type = Marshal.ReadInt32(info);
                    var tenantName = Marshal.PtrToStringUni(Marshal.ReadIntPtr(info, IntPtr.Size * 6));
                    if (type == 1) return (JoinKind.EntraId, tenantName);
                    if (type == 2) return (JoinKind.EntraRegistered, tenantName);
                }
                finally
                {
                    NetFreeAadJoinInformation(info);
                }
            }
            if (NetGetJoinInformation(null, out var name, out var status) == 0)
            {
                try
                {
                    var text = Marshal.PtrToStringUni(name);
                    return status == 3 ? (JoinKind.Domain, text) : (JoinKind.Workgroup, null);
                }
                finally
                {
                    NetApiBufferFree(name);
                }
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
        }
        return (JoinKind.Unknown, null);
    }

    // ---------- Recorded problems ----------

    public static IReadOnlyList<RecordedEvent> ReadRecordedEvents() => ReadRecordedEventsChecked().Events;

    /// <summary>The recorded problems and whether every log that exists could be read (R-02: a refused or broken log
    /// makes the result "not known", not "none").</summary>
    public static (IReadOnlyList<RecordedEvent> Events, bool AllRead) ReadRecordedEventsChecked()
    {
        var list = new List<RecordedEvent>();
        var allRead = true;
        var ms = (long)RecordedProblems.Period.TotalMilliseconds;
        foreach (var group in RecordedProblems.Sources.GroupBy(s => s.Log))
        {
            var parts = group.Select(s =>
            {
                var ids = s.Ids.Length == 0 ? "(Level=1 or Level=2)" : "(" + string.Join(" or ", s.Ids.Select(i => $"EventID={i}")) + ")";
                return $"(Provider[@Name='{s.Provider}'] and {ids})";
            });
            var xpath = $"*[System[({string.Join(" or ", parts)}) and TimeCreated[timediff(@SystemTime) <= {ms}]]]";
            try
            {
                using var reader = new EventLogReader(new EventLogQuery(group.Key, PathType.LogName, xpath) { ReverseDirection = true });
                for (var n = 0; n < 500 && reader.ReadEvent() is { } e; n++)
                {
                    using (e)
                    {
                        list.Add(new RecordedEvent(
                            e.TimeCreated is { } t ? new DateTimeOffset(t) : DateTimeOffset.MinValue,
                            group.Key, e.ProviderName ?? "", e.Id, e.Level is 1 or 2, Detail(e), Code(e)));
                    }
                }
            }
            catch (EventLogNotFoundException)
            {
                // A log that does not exist on this PC is simply skipped.
            }
            catch (Exception ex) when (ex is EventLogException or UnauthorizedAccessException)
            {
                allRead = false; // there but not readable: the page says "could not be read"
                Cetox.Core.Diagnostics.Diag.Problem("status", $"log {group.Key} not read", ex);
            }
        }
        return (list, allRead);
    }

    /// <summary>The useful part of an entry: the program for crashes, the update title for failed updates, otherwise
    /// the start of the message (which holds the error code).</summary>
    private static string? Detail(EventRecord e)
    {
        try
        {
            switch (e.ProviderName, e.Id)
            {
                case ("Application Error", 1000) or ("Application Hang", 1002):
                    return e.Properties.Count > 0 ? e.Properties[0].Value as string : null;
                case ("Microsoft-Windows-WindowsUpdateClient", 20):
                    // The update's title (driver updates have no KB number): the longest text that is not a code or id.
                    return e.Properties.Select(p => p.Value as string)
                        .Where(v => v is not null && UpdateHistory.AsCode(v) is null && !Guid.TryParse(v, out _))
                        .OrderByDescending(v => v!.Length).FirstOrDefault();
                default:
                    var text = e.FormatDescription() ?? string.Join(" ", e.Properties.Select(p => p.Value?.ToString()));
                    return text.Length > 300 ? text[..300] : text;
            }
        }
        catch (EventLogException)
        {
            return null;
        }
    }

    /// <summary>An error code kept in the entry's data (failed updates); others carry theirs in the message.</summary>
    private static string? Code(EventRecord e)
    {
        try
        {
            return e.ProviderName == "Microsoft-Windows-WindowsUpdateClient" && e.Properties.Count > 0 ? UpdateHistory.AsCode(e.Properties[0].Value) : null;
        }
        catch (EventLogException)
        {
            return null;
        }
    }

    // ---------- Helpers ----------

    private static RegistryKey? OpenLocal(string path)
    {
        try
        {
            return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(path, writable: false);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    /// <summary>A WMI query that never throws: an unknown namespace or a refused query gives an empty list.</summary>
    private static List<ManagementBaseObject> Query(string scope, string wql) => QueryOrNull(scope, wql) ?? [];

    /// <summary>The same, but null when the query failed, for answers where "none found" would be a claim (R-02).</summary>
    private static List<ManagementBaseObject>? QueryOrNull(string scope, string wql)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(scope, wql) { Options = { Timeout = TimeSpan.FromSeconds(15) } };
            return searcher.Get().Cast<ManagementBaseObject>().ToList();
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private const uint TbsTpmNotFound = 0x8028400F;

    [StructLayout(LayoutKind.Sequential)]
    private struct TpmDeviceInfo
    {
        public uint StructVersion;
        public uint TpmVersion;
        public uint TpmInterfaceType;
        public uint TpmImpRevision;
    }

    [DllImport("tbs.dll")]
    private static extern uint Tbsi_GetDeviceInfo(uint size, ref TpmDeviceInfo info);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetGetJoinInformation(string? server, out IntPtr name, out int status);

    [DllImport("netapi32.dll")]
    private static extern int NetApiBufferFree(IntPtr buffer);

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetGetAadJoinInformation(string? tenantId, out IntPtr info);

    [DllImport("netapi32.dll")]
    private static extern void NetFreeAadJoinInformation(IntPtr info);
}
