using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cetox.Core.Actions;

/// <summary>A place only an administrator can clean (FR-16): folders (and single files) under Windows.</summary>
/// <param name="OlderThan">Only files not changed for this long (Windows' own temporary folder: one day).</param>
public sealed record AdminPlace(string Id, IReadOnlyList<string> Folders, IReadOnlyList<string> Files, TimeSpan? OlderThan = null);

/// <summary>
/// The fixed list the administrator helper accepts (0.9 plan, section 6). It is built into the program and never taken
/// from a plan: the helper refuses a whole plan if a single file in it is not inside one of these places. Paths use the
/// same tokens as <see cref="Cleanup.CleanupCatalog"/> ({Windows}), always of the real PC (never a test sandbox).
/// </summary>
public static class AdminCatalog
{
    public static readonly IReadOnlyList<AdminPlace> Places =
    [
        new("windows-temp", [@"{Windows}\Temp"], [], OlderThan: TimeSpan.FromDays(1)),
        new("update-downloads", [@"{Windows}\SoftwareDistribution\Download"], []),
        new("delivery-optimization", [@"{Windows}\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"], []),
        new("memory-dumps", [@"{Windows}\Minidump", @"{Windows}\LiveKernelReports"], [@"{Windows}\MEMORY.DMP"]),
    ];

    /// <summary>Folders in Program Files of apps that are no longer installed (0.9 plan section 6, Q46 A): found again by
    /// the helper itself before anything is touched, and only ever moved to the Recycle Bin.</summary>
    public const string ProgramLeftovers = "program-leftovers";
    public const long ProgramLeftoverMin = 100L << 20;
    public static readonly TimeSpan ProgramLeftoverUntouched = TimeSpan.FromDays(180);

    /// <summary>Program Files folders that belong to Windows or are shared by many programs: never a leftover.</summary>
    private static readonly HashSet<string> KeptProgramFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Common Files", "Internet Explorer", "MSBuild", "Reference Assemblies", "dotnet", "WindowsApps", "ModifiableWindowsApps",
        "Uninstall Information", "PackageManagement", "IIS", "IIS Express", "WindowsPowerShell", "Cetox", "desktop.ini",
        "Online Services", "Embedded Lockdown Manager", "Application Verifier", "Intel", "NVIDIA Corporation", "AMD", "Realtek",
        "Dell", "HP", "Lenovo", "ASUS", "Java", "Git", "nodejs", "PowerShell", "Docker",
    };

    public static bool Has(string placeId) => placeId is ProgramLeftovers or OldDrivers.PlaceId || Places.Any(p => p.Id == placeId);

    /// <summary>
    /// Whether a folder directly in Program Files could be left over from an uninstalled app: not Windows' own or a
    /// shared folder, its name matched by no installed program or publisher, and no path that Windows still uses (an
    /// install location, an uninstaller, a service, a running program, a startup entry) inside it or above it.
    /// </summary>
    public static bool MaybeProgramLeftover(string folder, IReadOnlyCollection<string> installedNames, IReadOnlyCollection<string> usedPaths)
    {
        var trimmed = folder.TrimEnd('\\');
        var name = trimmed[(trimmed.LastIndexOf('\\') + 1)..]; // Windows paths as text (the same on every test machine)
        if (KeptProgramFolders.Contains(name) || name.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Windows", StringComparison.OrdinalIgnoreCase)) return false;
        var plain = Plain(name);
        if (plain.Length < 3) return false;
        if (installedNames.Select(Plain).Where(n => n.Length >= 3).Any(n => n.Contains(plain, StringComparison.Ordinal) || plain.Contains(n, StringComparison.Ordinal)))
            return false;
        if (SafetyGuard.Normal(folder) is not { } f) return false;
        foreach (var used in usedPaths)
            if (SafetyGuard.Normal(used) is { } u && (string.Equals(u, f, StringComparison.OrdinalIgnoreCase) || SafetyGuard.Inside(u, f) || SafetyGuard.Inside(f, u)))
                return false;
        return true;
    }

    private static string Plain(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    public static string Expand(string pattern, IReadOnlyDictionary<string, string> tokens)
    {
        var path = pattern;
        foreach (var (key, value) in tokens) path = path.Replace("{" + key + "}", value, StringComparison.OrdinalIgnoreCase);
        return path;
    }

    /// <summary>
    /// Every file of the given places, as the administrator helper lists them for the review (the same rules as the
    /// user's own places: links are not followed; Windows' temporary folder only after a day, and a sub-folder a running
    /// program still uses is left alone as a whole, Q49 A).
    /// </summary>
    public static IReadOnlyList<PlannedFile> List(IEnumerable<string> placeIds, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now,
        IReadOnlyCollection<string> running, CancellationToken cancel = default)
    {
        var list = new List<PlannedFile>();
        foreach (var place in Places.Where(p => placeIds.Contains(p.Id)))
        {
            foreach (var folder in place.Folders.Select(f => Expand(f, tokens)))
                Cleanup.CleanupMeasurer.Walk(folder, null, place.OlderThan is { } age ? now - age : null, cancel,
                    (path, size, changed) => list.Add(new PlannedFile(path, size, changed, place.Id, folder)),
                    skipSubfolder: place.OlderThan is null ? null : sub => Cleanup.TempRules.InUse(sub, now, running));
            foreach (var file in place.Files.Select(f => Expand(f, tokens)))
            {
                try
                {
                    var info = new FileInfo(file);
                    if (!info.Exists || (info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    var changed = info.LastWriteTimeUtc > info.CreationTimeUtc ? info.LastWriteTimeUtc : info.CreationTimeUtc;
                    list.Add(new PlannedFile(file, info.Length, changed, place.Id, Parent(file)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        return list;
    }

    /// <summary>The note for IT: each place, where it is and how big it is, as far as this account can see.</summary>
    /// <param name="found">What the look found, by place.</param>
    public static List<string> NoteForIt(TextSet t, IEnumerable<Cleanup.CleanupLocation> places, IReadOnlyList<Cleanup.CleanupItem> found, string windowsFolder)
    {
        var lines = new List<string> { t.AdminReportTitle, "" };
        var tokens = new Dictionary<string, string> { ["Windows"] = windowsFolder };
        foreach (var place in places)
        {
            var admin = Places.FirstOrDefault(p => p.Id == place.Id);
            var item = found.FirstOrDefault(i => i.Location.Id == place.Id);
            var size = item is { NotReadable: false } ? SizeFormat.Bytes(item.Bytes) : t.SizeNotReadable;
            lines.Add($"- {t.PlaceName(place.Id)} ({size})" + (admin?.OlderThan is null ? "" : $", {t.AdminReportOlder}"));
            if (admin is not null) lines.AddRange(admin.Folders.Concat(admin.Files).Select(f => "    " + Expand(f, tokens)));
            else lines.AddRange((item?.Entries ?? []).Select(e => "    " + e.Path)); // old drivers, program leftovers: what the look found
        }
        lines.Add("");
        lines.Add(t.AdminReportHow);
        return lines;
    }

    /// <summary>The folder a single listed file is in (its place's root).</summary>
    public static string Parent(string path) => path[..path.LastIndexOf('\\')];

    /// <summary>Null when the administrator helper may remove the file; otherwise why the plan is refused.</summary>
    public static string? Refuse(PlannedFile file, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now)
    {
        if (Places.FirstOrDefault(p => p.Id == file.PlaceId) is not { } place) return Reasons.NotAdminPlace;
        if (SafetyGuard.Normal(file.Path) is not { } path || SafetyGuard.Normal(file.Root) is not { } root) return Reasons.NotPlainPath;
        if (file.KeepCopy is not null || file.CopyFolder is not null || file.UserChose) return Reasons.NotWindowsPlace;
        var inFolder = place.Folders.Select(f => SafetyGuard.Normal(Expand(f, tokens))).OfType<string>()
            .Any(f => string.Equals(f, root, StringComparison.OrdinalIgnoreCase) && SafetyGuard.Inside(path, root));
        var isFile = place.Files.Select(f => SafetyGuard.Normal(Expand(f, tokens))).OfType<string>()
            .Any(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase) && string.Equals(Parent(f), root, StringComparison.OrdinalIgnoreCase));
        if (!inFolder && !isFile) return Reasons.OutsideAdminPlace;
        if (place.OlderThan is { } age && file.ChangedUtc > (now - age).UtcDateTime) return Reasons.TooRecent;
        return null;
    }
}

/// <summary>
/// What Cetox and its administrator helper say to each other through a private pipe (one JSON object per line). The
/// helper writes nothing to disk itself: its log lines go back through the pipe and Cetox writes them to the user's
/// log, acknowledging each one before the helper touches a file (no log, no action, L-04).
/// </summary>
public static class AdminProtocol
{
    /// <param name="T">"plan" (Cetox → helper, Data: the plan as Base64), "log" (helper → Cetox, Data: one log line),
    /// "ok"/"no" (Cetox → helper: the line was written or not), "list" (helper → Cetox, Data: the files found, before the plan),
    /// "refused" (helper → Cetox, Data: why), "done" (helper → Cetox).</param>
    public sealed record Message(string T, string? Data = null);

    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Write(Message m) => JsonSerializer.Serialize(m, Json);

    public static Message? Read(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        try { return JsonSerializer.Deserialize<Message>(line, Json); }
        catch (JsonException) { return null; }
    }

    public static byte[] PlanBytes(CleanupPlan plan) => JsonSerializer.SerializeToUtf8Bytes(plan, Json);

    public static CleanupPlan? PlanFrom(byte[] bytes)
    {
        try { return JsonSerializer.Deserialize<CleanupPlan>(bytes, Json); }
        catch (JsonException) { return null; }
    }

    public static byte[] Bytes<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, Json);

    public static T? From<T>(byte[] bytes) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(bytes, Json); }
        catch (JsonException) { return null; }
    }

    /// <summary>A user's SID as Cetox passes the window's account to the helper (local, domain, Microsoft or work
    /// accounts); nothing else is accepted on the command line.</summary>
    public static bool IsUserSid(string sid) =>
        System.Text.RegularExpressions.Regex.IsMatch(sid, @"^S-1-(5-21|12-1)(-[0-9]{1,10}){4,5}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// Whether the helper answers a pipe (D-056): one made by the account it runs as (or, when the window already ran
    /// as administrator, owned by Administrators), or by the account of the window that started it (a standard account
    /// where an administrator typed their name and password into Windows' prompt).
    /// </summary>
    public static bool PipeOwnerAccepted(string pipeOwner, string helperUser, string? helperTokenOwner, string? windowUser) =>
        pipeOwner == helperUser || pipeOwner == helperTokenOwner || (windowUser is not null && pipeOwner == windowUser);

    public static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    public static string FilesJson(IReadOnlyList<PlannedFile> files) => JsonSerializer.Serialize(files, Json);

    public static IReadOnlyList<PlannedFile>? FilesFrom(string? json)
    {
        if (json is null) return null;
        try { return JsonSerializer.Deserialize<List<PlannedFile>>(json, Json); }
        catch (JsonException) { return null; }
    }

    /// <summary>The files whose entry comes back from the pipe exactly as it was sent. NTFS allows names with broken
    /// characters that do not; one of those would make every plan look changed, so it is left out of the list
    /// (review 0.15, L3).</summary>
    public static IReadOnlyList<PlannedFile> Sendable(IReadOnlyList<PlannedFile> files) =>
        FilesFrom(FilesJson(files)) is { } back && back.Count == files.Count ? files.Where((f, i) => f == back[i]).ToList() : [];

    /// <summary>
    /// The plan the helper will run, checked as a whole before any file is touched: confirmed; every file one of those
    /// this same helper found and sent for the review, unchanged in every field (review X-03, X-10); deleted for good
    /// (Windows' own files are never moved to a place the user can change, so a link swapped in meanwhile cannot redirect
    /// them); every file still inside the administrator list, and no program started using its folder since.
    /// Null when the plan may run; otherwise why it is refused.
    /// </summary>
    /// <param name="listed">What this helper listed in this run.</param>
    /// <param name="inUse">Whether a sub-folder of Windows' temporary folder is in use now (Q49 A).</param>
    /// <param name="leftoverFolders">Program Files leftovers as the helper finds them now (asked only for such a plan).</param>
    public static string? Check(byte[] bytes, IReadOnlyList<PlannedFile> listed, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now,
        out CleanupPlan? plan, Func<IReadOnlyCollection<string>>? leftoverFolders = null, Func<string, bool>? inUse = null)
    {
        plan = PlanFrom(bytes);
        if (plan?.Files is null || plan.Files.Any(f => f?.Path is null || f.Root is null)) return Reasons.PlanUnread;
        if (!plan.Confirmed) return Reasons.PlanNotConfirmed;
        if (plan.Files.Count == 0) return Reasons.PlanEmpty;
        var own = listed.ToHashSet();
        if (plan.Files.Any(f => !own.Contains(f))) return Reasons.PlanNotListed;
        if (plan.Files.Distinct().Count() != plan.Files.Count) return Reasons.PlanTwice;
        if (plan.Files.Any(f => f.KeepCopy is not null || f.CopyFolder is not null)) return Reasons.PlanWrongFields;
        var leftovers = plan.Files.Count(f => f.PlaceId == AdminCatalog.ProgramLeftovers);
        if (leftovers > 0)
        {
            if (leftovers != plan.Files.Count) return "Windows' own places and program leftovers are cleaned in separate steps";
            if (plan.Way != RemoveWay.RecycleBin || plan.HoldingDrive is not null) return Reasons.LeftoversOnlyBin;
            var found = (leftoverFolders?.Invoke() ?? []).Select(SafetyGuard.Normal).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var f in plan.Files)
                if (SafetyGuard.Normal(f.Path) is not { } p || SafetyGuard.Normal(f.Root) is not { } r || !found.Contains(r) || !SafetyGuard.Inside(p, r))
                    return Reasons.NotLeftover;
            return null;
        }
        if (plan.Way != RemoveWay.Permanent || plan.HoldingDrive is not null) return "Windows' own files are only deleted";
        foreach (var f in plan.Files)
            if (AdminCatalog.Refuse(f, tokens, now) is { } why) return why;
        if (inUse is not null && plan.Files.Where(f => f.PlaceId == "windows-temp").Select(SubFolder).OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase).Any(inUse))
            return Reasons.FolderNowInUse;
        return null;
    }

    /// <summary>The direct sub-folder of its place a file lies in; null for a file directly in the place.</summary>
    private static string? SubFolder(PlannedFile f)
    {
        var rest = f.Path[(f.Root.TrimEnd('\\').Length + 1)..];
        var end = rest.IndexOf('\\', StringComparison.Ordinal);
        return end < 0 ? null : f.Path[..(f.Root.TrimEnd('\\').Length + 1 + end)];
    }

    /// <summary>One message is at most this long (a plan of several hundred thousand files); more is refused unread (review X-10).</summary>
    public const int MaxLine = 256 << 20;

    /// <summary>A line from the pipe, at most <paramref name="max"/> characters: null at the end, or when it is longer.</summary>
    public static string? ReadLimited(TextReader reader, int max = MaxLine)
    {
        var line = new System.Text.StringBuilder();
        int c;
        while ((c = reader.Read()) >= 0)
        {
            if (c == '\n') return line.ToString().TrimEnd('\r');
            if (line.Length >= max) return null;
            line.Append((char)c);
        }
        return line.Length > 0 ? line.ToString() : null;
    }
}
