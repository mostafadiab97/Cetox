using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using Cetox.Core.Actions;

namespace Cetox.Windows;

/// <summary>
/// The administrator helper (FR-16, 0.9 plan section 6): Cetox's own installed program file, started by Cetox with
/// Windows' "run as administrator" prompt. It does one job and ends; it never opens a window and writes nothing to disk:
/// it talks to the Cetox window that started it through a private pipe that only this user can open.
/// <list type="bullet">
/// <item>"--admin-clean &lt;pipe&gt;": lists the files of the fixed administrator places for the review, then waits for the
/// approved plan on the same pipe (one prompt per batch, 0.15.0). It runs only files it listed itself in this run
/// (<see cref="AdminProtocol.Check"/>) and deletes exactly those through their handles; each log line goes back through
/// the pipe and is written by Cetox before the helper goes on. Back, a closed window or <see cref="WaitForPlan"/>
/// without an answer end it with nothing changed.</item>
/// <item>"--admin-startup" and "--admin-drivers &lt;pipe&gt; &lt;sha256&gt;": one job whose list needs no administrator
/// rights, so it comes with the prompt; each entry is looked up again by the helper.</item>
/// </list>
/// </summary>
public static class AdminHelper
{
    public const string CleanArg = "--admin-clean", StartupArg = "--admin-startup", DriversArg = "--admin-drivers";

    /// <summary>How long the helper waits, with administrator rights, for the user to decide about the list.</summary>
    public static readonly TimeSpan WaitForPlan = TimeSpan.FromMinutes(30);

    /// <summary>Tests wait less; never more. (Windows gives a program started with its prompt a fresh environment, so this
    /// does not reach a real one.)</summary>
    private static TimeSpan Wait() => Environment.GetEnvironmentVariable("CETOX_UI_TEST") == "1"
        && int.TryParse(Environment.GetEnvironmentVariable("CETOX_TEST_ADMIN_WAIT"), out var seconds) && seconds is > 0 and < 60 ? TimeSpan.FromSeconds(seconds) : WaitForPlan;

    public const int ExitExpired = 6;

    /// <summary>Ends this process at once. Not Environment.Exit: that first runs the closing code of every loaded library, which
    /// Windows documents may wait for ever for a thread it has just ended; the helper once stayed that way in a build, with
    /// administrator rights. Nothing is lost here: nobody answered, so nothing was begun.</summary>
    private static void EndNow(int code)
    {
        TerminateProcess(GetCurrentProcess(), (uint)code);
        Environment.Exit(code); // only if Windows refused
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool TerminateProcess(IntPtr process, uint code);

    /// <summary>Exit codes: 0 done, 2 error, 3 plan refused, 4 not running as administrator, 5 bad command line, 6 no
    /// answer in time.</summary>
    public static bool Wants(string[] args) => args.Length > 0 && args[0] is CleanArg or StartupArg or DriversArg;

    private static readonly System.Text.RegularExpressions.Regex PipeName = new("^cetox-admin-[0-9a-f]{32}$");
    private static readonly System.Text.RegularExpressions.Regex Sha = new("^[0-9a-f]{64}$");

    public static int Run(string[] args)
    {
        if (args.Length < 2 || !PipeName.IsMatch(args[1]) || (args[0] != CleanArg && (args.Length < 3 || !Sha.IsMatch(args[2])))) return 5;
        // The window's own account, last on the command line (D-056: on a standard account the helper runs as the
        // administrator who typed their password into Windows' prompt).
        var windowUser = args[^1].StartsWith("S-1-", StringComparison.Ordinal) ? args[^1] : null;
        if (windowUser is not null && !AdminProtocol.IsUserSid(windowUser)) return 5;
        if (!IsElevated()) return 4;
        if (Environment.ProcessPath is not { } self
            || LongPaths.InTemp(self)) return 5; // never elevated from %TEMP% (L-01)
        try
        {
            using var pipe = new NamedPipeClientStream(".", args[1], PipeDirection.InOut, PipeOptions.None, TokenImpersonationLevel.Identification);
            pipe.Connect(30_000);
            // Only a pipe made by the Cetox window that started this helper is answered (.NET's own "current user only"
            // check compares with the elevated token's owner, the Administrators group, so it is done here).
            bool otherAccount;
            using (var me = WindowsIdentity.GetCurrent())
            {
                if (pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner
                    || !AdminProtocol.PipeOwnerAccepted(owner.Value, me.User!.Value, me.Owner?.Value, windowUser))
                    return 5;
                otherAccount = windowUser is not null && windowUser != me.User.Value;
            }
            using var reader = new StreamReader(pipe, new UTF8Encoding(false));
            // Not disposed: every line is sent at once, and a last flush after the user went back (the pipe is closed then)
            // would turn a clean end into an error.
            var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
            void Send(string type, string? data = null) => writer.WriteLine(AdminProtocol.Write(new AdminProtocol.Message(type, data)));
            var tokens = RealTokens();
            var now = DateTimeOffset.Now;
            IReadOnlyList<PlannedFile> listed = [];
            Timer? limit = null;
            var answered = 0;
            if (args[0] == CleanArg)
            {
                var all = AdminCatalog.List(AdminCatalog.Places.Select(p => p.Id), tokens, now, ProcessProbe.RunningNames())
                    .Concat(ProgramLeftovers.Files(now)).ToList();
                listed = AdminProtocol.Sendable(all);
                if (listed.Count < all.Count) Send("left-out", (all.Count - listed.Count).ToString(System.Globalization.CultureInfo.InvariantCulture));
                Send("list", AdminProtocol.FilesJson(listed));
                // Never left waiting with administrator rights: the process itself ends, whatever the read below does.
                limit = new Timer(_ => { if (Interlocked.Exchange(ref answered, 1) == 0) EndNow(ExitExpired); }, null, Wait(), Timeout.InfiniteTimeSpan);
            }
            var line = AdminProtocol.ReadLimited(reader);
            if (Interlocked.Exchange(ref answered, 1) != 0) return ExitExpired;
            limit?.Dispose();
            if (line is null && args[0] == CleanArg) return 0; // the user went back or closed Cetox: nothing to do
            now = DateTimeOffset.Now; // the review may have taken a while
            var first = AdminProtocol.Read(line);
            byte[] bytes;
            try { bytes = first is { T: "plan", Data: { } data } ? Convert.FromBase64String(data) : []; }
            catch (FormatException) { bytes = []; }
            if (args[0] == DriversArg)
            {
                var outcome = Drivers(bytes, args[2], new PipeLog(reader, writer), now, out var refusal);
                if (refusal is not null)
                {
                    Send("refused", refusal);
                    return 3;
                }
                Send("result", System.Text.Json.JsonSerializer.Serialize(outcome));
                Send("done");
                return 0;
            }
            if (args[0] == StartupArg)
            {
                var outcome = Startup(bytes, args[2], new PipeLog(reader, writer), now, out var refusal);
                if (refusal is not null)
                {
                    Send("refused", refusal);
                    return 3;
                }
                Send("result", System.Text.Json.JsonSerializer.Serialize(outcome));
                Send("done");
                return 0;
            }
            var running = new Lazy<IReadOnlyCollection<string>>(ProcessProbe.RunningNames);
            if (AdminProtocol.Check(bytes, listed, tokens, now, out var plan, () => ProgramLeftovers.Find(now).Select(f => f.Folder).ToList(),
                    inUse: folder => Cetox.Core.Cleanup.TempRules.InUse(folder, now, running.Value)) is { } why)
            {
                Send("refused", why);
                return 3;
            }
            // Leftovers go to the Recycle Bin only, and only when it can take them without Windows throwing anything away
            // (review 0.9, 3): otherwise the whole plan is refused, nothing touched.
            // The Recycle Bin belongs to the account that moves the files: on a standard account that would be the
            // administrator's bin, out of the user's reach, so program leftovers are not moved that way (D-056).
            if (plan!.Way == RemoveWay.RecycleBin && otherAccount)
            {
                Send("refused", Reasons.LeftoversOtherBin);
                return 3;
            }
            if (plan.Way == RemoveWay.RecycleBin && plan.Files.GroupBy(f => f.Path[..2], StringComparer.OrdinalIgnoreCase)
                    .Any(g => !ShellRecycleBin.Fits(g.Key, g.Sum(f => f.Size), g.Max(f => f.Size))))
            {
                Send("refused", Reasons.BinTooSmall);
                return 3;
            }
            // The allow-list above decided which files; the guard still checks each one again just before acting, and
            // FileActions deletes through the handle it opened and checked (a link swapped in meanwhile is refused).
            var runner = new ActionRunner(new FileActions(new ShellRecycleBin(IntPtr.Zero)), new PipeLog(reader, writer), new SafetyGuard([], []));
            runner.Run(plan!);
            Send("done");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException or InvalidOperationException)
        {
            return 2;
        }
    }

    /// <summary>Entries of all users (FR-14): the approved job, checked against its hash, each entry found again on
    /// this PC's own list (never a key name taken on trust), then Windows' own switch as for this user's entries.</summary>
    private static IReadOnlyList<Cetox.Core.Startup.StartupOutcome> Startup(byte[] bytes, string hash, IActionLog log, DateTimeOffset now, out string? refusal)
    {
        refusal = null;
        if (!string.Equals(AdminProtocol.Hash(bytes), hash, StringComparison.OrdinalIgnoreCase)) { refusal = Reasons.PlanChanged; return []; }
        if (AdminProtocol.From<Cetox.Core.Startup.StartupJob>(bytes) is not { Items.Count: > 0 } job) { refusal = Reasons.PlanUnread; return []; }
        var all = StartupProbe.Read().Where(i => i.Scope == Cetox.Core.Startup.StartupScope.AllUsers && i.Key is not null).ToList();
        var items = new List<Cetox.Core.Startup.StartupItem>();
        var gone = new List<Cetox.Core.Startup.StartupOutcome>(); // taken away since the list was read: named, and the others go on (APP-01)
        foreach (var r in job.Items)
        {
            var found = all.FirstOrDefault(i => i.Key == r.Key && i.Source == r.Source && i.Wow32 == r.Wow32);
            if (found is null) gone.Add(new(r.Key, r.Source, r.Wow32, false, "gone"));
            else items.Add(found);
        }
        if (items.Count == 0) { refusal = Reasons.NotStartupEntry; return []; }
        return StartupSwitch.Apply(items, job.On, log, now, localMachine: Microsoft.Win32.Registry.LocalMachine)
            .Select(x => new Cetox.Core.Startup.StartupOutcome(x.Item.Key!, x.Item.Source, x.Item.Wow32, x.Done, x.Why)).Concat(gone).ToList();
    }

    /// <summary>Old drivers: the approved list of published names, checked against its hash; each must be an old driver
    /// on this PC now (replaced and used by no device, found again here); the log line first; then Windows' own call.</summary>
    private static IReadOnlyList<OldDrivers.Outcome> Drivers(byte[] bytes, string hash, IActionLog log, DateTimeOffset now, out string? refusal)
    {
        refusal = null;
        if (!string.Equals(AdminProtocol.Hash(bytes), hash, StringComparison.OrdinalIgnoreCase)) { refusal = Reasons.PlanChanged; return []; }
        if (AdminProtocol.From<List<string>>(bytes) is not { Count: > 0 } infs || !infs.All(OldDrivers.IsPublishedName)) { refusal = Reasons.PlanUnread; return []; }
        HashSet<string> old;
        try { old = DriverStore.Old().Select(p => p.Inf).ToHashSet(StringComparer.OrdinalIgnoreCase); }
        catch (IOException ex) { refusal = ex.Message; return []; } // not known which are unused: none goes
        if (infs.FirstOrDefault(i => !old.Contains(i)) is { } stranger) { refusal = Reasons.With(Reasons.NotOldDriver, stranger); return []; }
        if (!log.Append(ActionLogFormat.Note("driver-remove", "drivers-" + now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture), now, infs)))
            return infs.Select(i => new OldDrivers.Outcome(i, false, "log", false)).ToList();
        return infs.Select(i => DriverStore.Remove(i, out var restart) is { } why ? new OldDrivers.Outcome(i, false, why, false) : new OldDrivers.Outcome(i, true, null, restart)).ToList();
    }

    public static bool IsElevated()
    {
        using var me = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator);
    }

    /// <summary>Always the real Windows folder: a test sandbox never reaches the helper.</summary>
    private static Dictionary<string, string> RealTokens() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["Windows"] = Environment.GetFolderPath(Environment.SpecialFolder.Windows),
    };

    /// <summary>The runner's log, written by the Cetox window: a line counts as written only when Cetox says so.</summary>
    private sealed class PipeLog(StreamReader reader, StreamWriter writer) : IActionLog
    {
        public bool Append(string line)
        {
            writer.WriteLine(AdminProtocol.Write(new AdminProtocol.Message("log", line)));
            return AdminProtocol.Read(AdminProtocol.ReadLimited(reader, 1 << 16)) is { T: "ok" };
        }

        public IReadOnlyList<string> ReadAll() => [];
    }
}

/// <summary>
/// The Cetox window's side of the administrator helper: starts its own program file with Windows' prompt and talks to
/// it through a private pipe. Without administrator rights on this account nothing is started: the batch becomes a
/// report for IT (0.9 plan, section 6).
/// </summary>
public static class AdminBridge
{
    /// <summary>The answer when the user said no at Windows' prompt (ERROR_CANCELLED).</summary>
    public const string Declined = "declined";

    /// <summary>Windows refused to start the helper: nothing was changed, and the note for IT is the way on.</summary>
    public const string BlockedPrefix = "Windows did not allow it: ";

    /// <summary>No at the prompt, or the prompt was not allowed at all: either way nothing ran.</summary>
    public static bool NothingRan(string? problem) => problem == Declined || problem?.StartsWith(BlockedPrefix, StringComparison.Ordinal) == true;

    /// <summary>This account can approve Windows' prompt itself (an administrator, elevated or not).</summary>
    public static bool CanElevate()
    {
        using var me = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator)) return true;
        // A limited token of an administrator (the normal case with the prompt): the token says so.
        return GetTokenInformation(me.Token, TokenElevationTypeClass, out var type, sizeof(int), out _) && type == TokenElevationTypeLimited;
    }

    /// <param name="Session">The helper that made the list, waiting for the approved plan; null when there is a problem.</param>
    public sealed record ListResult(AdminSession? Session, string? Problem);

    public sealed record BatchRun(BatchResult? Result, string? Problem);

    /// <summary>One prompt: the helper lists the files of the administrator places and then waits for the plan
    /// (<see cref="AdminSession.RunAsync"/>). The caller disposes the session when the user goes back.</summary>
    public static Task<ListResult> OpenAsync(CancellationToken cancel) => Task.Run(async () =>
    {
        var (link, problem) = await Connect([AdminHelper.CleanArg, "{pipe}"], cancel);
        if (link is null) return new ListResult(null, problem ?? Reasons.HelperNotStarted);
        var leftOut = 0;
        try
        {
            while (await link.Reader.ReadLineAsync(cancel) is { } line)
            {
                var m = AdminProtocol.Read(line);
                if (m?.T == "refused") { problem = m.Data; break; }
                if (m?.T == "left-out" && int.TryParse(m.Data, out var n)) leftOut = n;
                if (m?.T != "list") continue;
                if (AdminProtocol.FilesFrom(m.Data) is { } files) return new ListResult(new AdminSession(link, files, leftOut), null);
                problem = Reasons.ListUnread;
                break;
            }
        }
        catch (IOException) { }
        catch { link.Dispose(); throw; }
        link.Dispose();
        return new ListResult(null, problem ?? Reasons.HelperStopped);
    }, cancel);

    /// <summary>Entries of all users turned off or on through the helper (one prompt). The log line is written here
    /// first, as for this user's entries.</summary>
    public static Task<(IReadOnlyList<Cetox.Core.Startup.StartupOutcome>? Outcomes, string? Problem)> StartupAsync(
        Cetox.Core.Startup.StartupJob job, IActionLog log, CancellationToken cancel) => Task.Run(async () =>
    {
        var bytes = AdminProtocol.Bytes(job);
        IReadOnlyList<Cetox.Core.Startup.StartupOutcome>? outcomes = null;
        var problem = await Session([AdminHelper.StartupArg, "{pipe}", AdminProtocol.Hash(bytes)], async (reader, writer) =>
        {
            await writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message("plan", Convert.ToBase64String(bytes))));
            while (await reader.ReadLineAsync(CancellationToken.None) is { } text)
            {
                var m = AdminProtocol.Read(text);
                switch (m?.T)
                {
                    case "log" when m.Data is { } line:
                        var parsed = ActionLogFormat.Parse([line]).FirstOrDefault();
                        var ok = parsed is { Type: "startup-on" or "startup-off" } && log.Append(line);
                        await writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message(ok ? "ok" : "no")));
                        break;
                    case "result" when m.Data is { } json:
                        try { outcomes = System.Text.Json.JsonSerializer.Deserialize<List<Cetox.Core.Startup.StartupOutcome>>(json); }
                        catch (System.Text.Json.JsonException) { }
                        break;
                    case "refused":
                        return m.Data ?? "refused";
                    case "done":
                        return null;
                }
            }
            return Reasons.HelperStopped;
        }, cancel);
        return (outcomes, problem ?? (outcomes is null ? Reasons.ResultUnread : null));
    }, cancel);

    /// <summary>Old drivers removed through the helper (one prompt); its log line is written here first.</summary>
    public static Task<(IReadOnlyList<OldDrivers.Outcome>? Outcomes, string? Problem)> DriversAsync(IReadOnlyList<string> infs, IActionLog log, CancellationToken cancel) =>
        Task.Run(async () =>
        {
            var bytes = AdminProtocol.Bytes(infs.ToList());
            IReadOnlyList<OldDrivers.Outcome>? outcomes = null;
            string? batch = null;
            var problem = await Session([AdminHelper.DriversArg, "{pipe}", AdminProtocol.Hash(bytes)], async (reader, writer) =>
            {
                await writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message("plan", Convert.ToBase64String(bytes))));
                while (await reader.ReadLineAsync(CancellationToken.None) is { } text)
                {
                    var m = AdminProtocol.Read(text);
                    switch (m?.T)
                    {
                        case "log" when m.Data is { } line:
                            var parsed = ActionLogFormat.Parse([line]).FirstOrDefault();
                            var ok = parsed is { Type: OldDrivers.Intention } && log.Append(line);
                            if (ok) batch = parsed!.Batch;
                            await writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message(ok ? "ok" : "no")));
                            break;
                        case "result" when m.Data is { } json:
                            try { outcomes = System.Text.Json.JsonSerializer.Deserialize<List<OldDrivers.Outcome>>(json); }
                            catch (System.Text.Json.JsonException) { }
                            break;
                        case "refused":
                            return m.Data ?? "refused";
                        case "done":
                            return null;
                    }
                }
                return Reasons.HelperStopped;
            }, cancel);
            // What really happened, per package (review D-07). A closing line that cannot be written is said.
            if (outcomes is not null && batch is not null && !log.Append(OldDrivers.Closing(batch, outcomes, DateTimeOffset.Now)))
                problem ??= Cetox.Core.Texts.Current.AdminLogNotClosed;
            Cetox.Core.Diagnostics.Diag.Info("admin", $"old drivers: {outcomes?.Count(o => o.Done) ?? 0} removed, {outcomes?.Count(o => !o.Done) ?? 0} not"
                + (problem is null ? "" : "; " + problem));
            return (outcomes, problem ?? (outcomes is null ? Reasons.ResultUnread : null));
        }, cancel);

    /// <summary>
    /// The private pipe to the helper: owned by this account; only this account and administrators may open it (the
    /// helper runs as an administrator, on a standard account as the one who typed their password into Windows'
    /// prompt, D-056); one instance, so nobody can open a second one under the same name.
    /// </summary>
    public static NamedPipeServerStream CreatePipe(string name)
    {
        using var me = WindowsIdentity.GetCurrent();
        var security = new PipeSecurity();
        security.SetOwner(me.User!);
        security.AddAccessRule(new PipeAccessRule(me.User!, PipeAccessRights.FullControl, System.Security.AccessControl.AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.ReadWrite,
            System.Security.AccessControl.AccessControlType.Allow));
        return NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
    }

    /// <summary>One prompt, one helper, one pipe. Returns null when the talk ended well, otherwise the problem.</summary>
    private static async Task<string?> Session(string[] args, Func<StreamReader, StreamWriter, Task<string?>> talk, CancellationToken cancel)
    {
        var (link, problem) = await Connect(args, cancel);
        if (link is null) return problem;
        using (link)
        {
            try { problem = await talk(link.Reader, link.Writer); }
            catch (IOException) { problem = Reasons.HelperStopped; }
            await link.WaitForExit();
            return problem;
        }
    }

    /// <summary>Starts the helper with Windows' prompt and connects to it; otherwise the problem.</summary>
    private static async Task<(AdminLink? Link, string? Problem)> Connect(string[] args, CancellationToken cancel)
    {
        var exe = Environment.ProcessPath;
        if (exe is null || !File.Exists(exe)) return (null, Reasons.NoProgramFile);
        if (LongPaths.InTemp(exe)) return (null, Reasons.RunsFromTemp); // L-01
        var name = "cetox-admin-" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        using var me = WindowsIdentity.GetCurrent();
        args = [.. args, me.User!.Value];
        var server = CreatePipe(name);
        System.Diagnostics.Process? helper = null;
        var handedOver = false;
        try
        {
            try
            {
                helper = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe)
                {
                    UseShellExecute = true,
                    Verb = "runas", // Windows' own prompt; Cetox never sees a password
                    Arguments = string.Join(' ', args.Select(a => a == "{pipe}" ? name : a)), // no spaces in any part
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                });
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                return (null, Declined);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // A company rule, Smart App Control or an antivirus program refused the start (second review).
                Cetox.Core.Diagnostics.Diag.Problem("admin", "Windows did not start the administrator helper", ex);
                return (null, BlockedPrefix + ex.Message);
            }
            if (helper is null) return (null, Reasons.HelperNotStartedByWindows);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(TimeSpan.FromMinutes(2));
            var connect = server.WaitForConnectionAsync(limit.Token);
            var exited = helper.WaitForExitAsync(limit.Token);
            try
            {
                if (await Task.WhenAny(connect, exited) != connect || !connect.IsCompletedSuccessfully)
                    return (null, HelperExit(helper) ?? Reasons.HelperSilent);
            }
            catch (OperationCanceledException)
            {
                return (null, Reasons.HelperSilent);
            }
            // The one that connected must be the program just started, not another program of this user that was quicker
            // and would answer with a list or log lines of its own (second review, pipe client).
            if (!ClientIs(server, helper)) return (null, Reasons.HelperStranger);
            handedOver = true;
            return (new AdminLink(server, helper), null);
        }
        finally
        {
            if (!handedOver)
            {
                await server.DisposeAsync();
                helper?.Dispose();
            }
        }
    }

    /// <summary>Whether the program at the other end of the pipe is <paramref name="expected"/>.</summary>
    public static bool ClientIs(NamedPipeServerStream server, System.Diagnostics.Process expected)
    {
        try { return GetNamedPipeClientProcessId(server.SafePipeHandle, out var id) && id == (uint)expected.Id; }
        catch (InvalidOperationException) { return false; } // the expected one has ended
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetNamedPipeClientProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint processId);

    private static string? HelperExit(System.Diagnostics.Process helper)
    {
        try
        {
            return helper.HasExited ? helper.ExitCode switch
            {
                4 => Reasons.HelperNoRights,
                5 => Reasons.HelperBadCommand,
                _ => null,
            } : null;
        }
        catch (InvalidOperationException) { return null; }
    }

    private const int TokenElevationTypeClass = 18, TokenElevationTypeLimited = 3;

    [System.Runtime.InteropServices.DllImport("advapi32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(IntPtr token, int infoClass, out int info, int length, out int returned);
}

/// <summary>The open pipe to a running helper. Closing it ends the helper: it reads the end of the pipe.</summary>
public sealed class AdminLink : IDisposable
{
    private readonly NamedPipeServerStream _server;
    private readonly System.Diagnostics.Process _helper;

    internal AdminLink(NamedPipeServerStream server, System.Diagnostics.Process helper)
    {
        _server = server;
        _helper = helper;
        Reader = new StreamReader(server, new UTF8Encoding(false), false, 1024, leaveOpen: true);
        Writer = new StreamWriter(server, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
    }

    public StreamReader Reader { get; }

    public StreamWriter Writer { get; }

    public async Task WaitForExit()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await _helper.WaitForExitAsync(limit.Token); }
        catch (OperationCanceledException) { }
    }

    /// <summary>The helper gave up waiting for the user's decision.</summary>
    public bool Expired
    {
        get
        {
            try { return _helper.HasExited && _helper.ExitCode == AdminHelper.ExitExpired; }
            catch (InvalidOperationException) { return false; }
        }
    }

    public void Dispose()
    {
        _server.Dispose(); // every written line was sent at once (AutoFlush), so nothing is left in the writer
        _helper.Dispose();
    }
}

/// <summary>A helper that has listed the administrator places and waits for the approved plan, or for the pipe to close.</summary>
public sealed class AdminSession : IDisposable
{
    private readonly AdminLink _link;

    internal AdminSession(AdminLink link, IReadOnlyList<PlannedFile> files, int leftOut) => (_link, Files, LeftOut) = (link, files, leftOut);

    public IReadOnlyList<PlannedFile> Files { get; }

    /// <summary>Files the helper found but could not put on the list.</summary>
    public int LeftOut { get; }

    /// <summary>Runs the approved plan. Each log line of the helper is written to <paramref name="log"/> here before the
    /// helper goes on; the result is read from the closing line. If the helper stops in the middle, a closing line says
    /// that the outcome of the remaining files is not known (never fail silently).</summary>
    public Task<AdminBridge.BatchRun> RunAsync(CleanupPlan plan, IActionLog log) => Task.Run(async () =>
    {
        ActionLogFormat.Line? started = null, finished = null;
        string? problem = null;
        var ended = false;
        try
        {
            await _link.Writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message("plan", Convert.ToBase64String(AdminProtocol.PlanBytes(plan)))));
            while (!ended && await _link.Reader.ReadLineAsync(CancellationToken.None) is { } text) // never cut off in the middle of a batch
            {
                var m = AdminProtocol.Read(text);
                switch (m?.T)
                {
                    case "log" when m.Data is { } line:
                        var parsed = ActionLogFormat.Parse([line]).FirstOrDefault();
                        var ok = parsed is not null && parsed.Batch == plan.Id && log.Append(line);
                        if (ok && parsed!.Type == "started") started = parsed;
                        if (ok && parsed!.Type == "finished") finished = parsed;
                        await _link.Writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message(ok ? "ok" : "no")));
                        break;
                    case "refused":
                        problem = m.Data ?? "refused";
                        ended = true;
                        break;
                    case "done":
                        ended = true;
                        break;
                }
            }
        }
        catch (IOException) { } // the helper has ended: said below
        await _link.WaitForExit();
        if (!ended) problem = started is null && _link.Expired ? Cetox.Core.Texts.Current.AdminListExpired : Reasons.HelperStopped;
        if (finished?.Results is { } results)
            return new AdminBridge.BatchRun(new BatchResult(plan.Id, plan.Way, results.Select(r => new FileResult(r.Path, r.Size, r.Outcome, r.Reason, r.Held)).ToList(),
                Started: true, LogComplete: true), problem);
        if (started is null) return new AdminBridge.BatchRun(null, problem ?? Reasons.HelperIdle);
        var unknown = plan.Files.Select(f => new FileResult(f.Path, f.Size, Outcome.Failed, Reasons.HelperStoppedUnknown)).ToList();
        var closed = log.Append(ActionLogFormat.Reconciled(plan.Id, unknown, DateTimeOffset.Now, Reasons.NoteHelperStopped));
        return new AdminBridge.BatchRun(new BatchResult(plan.Id, plan.Way, unknown, Started: true, LogComplete: closed), problem);
    });

    public void Dispose() => _link.Dispose();
}
