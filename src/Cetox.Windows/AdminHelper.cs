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
/// <item>"--admin-list &lt;pipe&gt;": lists the files of the fixed administrator places for the review.</item>
/// <item>"--admin-batch &lt;pipe&gt; &lt;sha256&gt;": receives the approved plan, checks it against the hash Cetox put on
/// the command line at the user's approval and against the fixed list (<see cref="AdminProtocol.Check"/>), then deletes
/// exactly those files through their handles; each log line goes back through the pipe and is written by Cetox before
/// the helper goes on.</item>
/// </list>
/// </summary>
public static class AdminHelper
{
    public const string ListArg = "--admin-list", BatchArg = "--admin-batch";

    /// <summary>Exit codes: 0 done, 2 error, 3 plan refused, 4 not running as administrator, 5 bad command line.</summary>
    public static bool Wants(string[] args) => args.Length > 0 && args[0] is ListArg or BatchArg;

    private static readonly System.Text.RegularExpressions.Regex PipeName = new("^cetox-admin-[0-9a-f]{32}$");
    private static readonly System.Text.RegularExpressions.Regex Sha = new("^[0-9a-f]{64}$");

    public static int Run(string[] args)
    {
        if (args.Length < 2 || !PipeName.IsMatch(args[1]) || (args[0] == BatchArg && (args.Length < 3 || !Sha.IsMatch(args[2])))) return 5;
        if (!IsElevated()) return 4;
        try
        {
            using var pipe = new NamedPipeClientStream(".", args[1], PipeDirection.InOut, PipeOptions.None);
            pipe.Connect(30_000);
            // Only a pipe made by this same user's Cetox window is answered (.NET's own "current user only" check compares
            // with the elevated token's owner, the Administrators group, so it is done here with the user's SID).
            using (var me = WindowsIdentity.GetCurrent())
                if (pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || (owner != me.User && owner != me.Owner))
                    return 5; // me.Owner: a window that already runs as administrator (then Administrators owns what it makes)
            using var reader = new StreamReader(pipe, new UTF8Encoding(false));
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            void Send(string type, string? data = null) => writer.WriteLine(AdminProtocol.Write(new AdminProtocol.Message(type, data)));
            var tokens = RealTokens();
            var now = DateTimeOffset.Now;
            if (args[0] == ListArg)
            {
                var files = AdminCatalog.List(AdminCatalog.Places.Select(p => p.Id), tokens, now, ProcessProbe.RunningNames());
                Send("list", AdminProtocol.FilesJson(files));
                Send("done");
                return 0;
            }
            var first = AdminProtocol.Read(reader.ReadLine());
            byte[] bytes;
            try { bytes = first is { T: "plan", Data: { } data } ? Convert.FromBase64String(data) : []; }
            catch (FormatException) { bytes = []; }
            if (AdminProtocol.Check(bytes, args[2], tokens, now, out var plan) is { } why)
            {
                Send("refused", why);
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
            return AdminProtocol.Read(reader.ReadLine()) is { T: "ok" };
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

    /// <summary>This account can approve Windows' prompt itself (an administrator, elevated or not).</summary>
    public static bool CanElevate()
    {
        using var me = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator)) return true;
        // A limited token of an administrator (the normal case with the prompt): the token says so.
        return GetTokenInformation(me.Token, TokenElevationTypeClass, out var type, sizeof(int), out _) && type == TokenElevationTypeLimited;
    }

    public sealed record ListResult(IReadOnlyList<PlannedFile>? Files, string? Problem);

    public sealed record BatchRun(BatchResult? Result, string? Problem);

    public static Task<ListResult> ListAsync(CancellationToken cancel) => Task.Run(async () =>
    {
        IReadOnlyList<PlannedFile>? files = null;
        var problem = await Session([AdminHelper.ListArg, "{pipe}"], async (reader, _) =>
        {
            while (await reader.ReadLineAsync(cancel) is { } line)
            {
                var m = AdminProtocol.Read(line);
                if (m?.T == "list") files = AdminProtocol.FilesFrom(m.Data);
                if (m?.T is "done" or "refused") return m.T == "done" ? null : m.Data;
            }
            return "the administrator helper stopped";
        }, cancel);
        return new ListResult(problem is null ? files ?? [] : null, problem ?? (files is null ? "the list could not be read" : null));
    }, cancel);

    /// <summary>Runs the approved plan. Each log line of the helper is written to <paramref name="log"/> here before the
    /// helper goes on; the result is read from the closing line. If the helper stops in the middle, a closing line says
    /// that the outcome of the remaining files is not known (never fail silently).</summary>
    public static Task<BatchRun> RunAsync(CleanupPlan plan, IActionLog log, CancellationToken cancel) => Task.Run(async () =>
    {
        var bytes = AdminProtocol.PlanBytes(plan);
        var hash = AdminProtocol.Hash(bytes);
        ActionLogFormat.Line? started = null, finished = null;
        var problem = await Session([AdminHelper.BatchArg, "{pipe}", hash], async (reader, writer) =>
        {
            await writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message("plan", Convert.ToBase64String(bytes))));
            while (await reader.ReadLineAsync(CancellationToken.None) is { } text) // never cut off in the middle of a batch
            {
                var m = AdminProtocol.Read(text);
                switch (m?.T)
                {
                    case "log" when m.Data is { } line:
                        var parsed = ActionLogFormat.Parse([line]).FirstOrDefault();
                        var ok = parsed is not null && parsed.Batch == plan.Id && log.Append(line);
                        if (ok && parsed!.Type == "started") started = parsed;
                        if (ok && parsed!.Type == "finished") finished = parsed;
                        await writer.WriteLineAsync(AdminProtocol.Write(new AdminProtocol.Message(ok ? "ok" : "no")));
                        break;
                    case "refused":
                        return m.Data ?? "refused";
                    case "done":
                        return null;
                }
            }
            return "the administrator helper stopped";
        }, cancel);
        if (finished?.Results is { } results)
            return new BatchRun(new BatchResult(plan.Id, plan.Way, results.Select(r => new FileResult(r.Path, r.Size, r.Outcome, r.Reason, r.Held)).ToList(),
                Started: true, LogComplete: true), problem);
        if (started is null) return new BatchRun(null, problem ?? "the administrator helper did not start");
        var unknown = plan.Files.Select(f => new FileResult(f.Path, f.Size, Outcome.Failed, "the administrator helper stopped; not known whether removed")).ToList();
        var closed = log.Append(ActionLogFormat.Reconciled(plan.Id, unknown, DateTimeOffset.Now, "admin-helper-stopped"));
        return new BatchRun(new BatchResult(plan.Id, plan.Way, unknown, Started: true, LogComplete: closed), problem);
    }, cancel);

    /// <summary>One prompt, one helper, one pipe. Returns null when the talk ended well, otherwise the problem.</summary>
    private static async Task<string?> Session(string[] args, Func<StreamReader, StreamWriter, Task<string?>> talk, CancellationToken cancel)
    {
        var exe = Environment.ProcessPath;
        if (exe is null || !File.Exists(exe)) return "Cetox's own program file was not found";
        var temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');
        if (SafetyGuard.Inside(exe, temp)) return "Cetox runs from the temporary folder; it never asks for administrator rights from there"; // L-01
        var name = "cetox-admin-" + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        System.Diagnostics.Process? helper;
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
            return Declined;
        }
        if (helper is null) return "Windows did not start the administrator helper";
        using (helper)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(TimeSpan.FromMinutes(2));
            var connect = server.WaitForConnectionAsync(limit.Token);
            var exited = helper.WaitForExitAsync(limit.Token);
            try
            {
                if (await Task.WhenAny(connect, exited) != connect || !connect.IsCompletedSuccessfully)
                    return HelperExit(helper) ?? "the administrator helper did not answer";
            }
            catch (OperationCanceledException)
            {
                return "the administrator helper did not answer";
            }
            using var reader = new StreamReader(server, new UTF8Encoding(false));
            using var writer = new StreamWriter(server, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            string? problem;
            try { problem = await talk(reader, writer); }
            catch (IOException) { problem = "the administrator helper stopped"; }
            try { await helper.WaitForExitAsync(new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token); }
            catch (OperationCanceledException) { }
            return problem;
        }
    }

    private static string? HelperExit(System.Diagnostics.Process helper)
    {
        try
        {
            return helper.HasExited ? helper.ExitCode switch
            {
                4 => "the helper did not get administrator rights",
                5 => "the helper's command line was refused",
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
