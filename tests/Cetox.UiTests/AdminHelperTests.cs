using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using Cetox.Core.Actions;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.UiTests;

/// <summary>
/// The administrator helper of the real program file (FR-16, 0.9 plan section 6), talked to like the Cetox window does.
/// The CI runner is an administrator without a prompt, so the helper is started directly. Refusals: a file the
/// helper did not list, a folder swapped for a link or taken into use meanwhile, no log line. Only files and
/// folders this test makes are touched. Skipped by name without CETOX_EXE.
/// </summary>
[Collection("Cetox app")]
public sealed class AdminHelperTests(ITestOutputHelper output)
{
    private static readonly string WinTemp = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

    private sealed record Talk(int ExitCode, List<AdminProtocol.Message> Messages, List<string> Logged);

    /// <summary>Starts the helper on a fresh pipe; answers its log lines with "ok" (or "no" when <paramref name="logWorks"/> is false).</summary>
    private static Talk Run(string exe, string mode, string? hash, byte[]? plan, bool logWorks = true, string? extra = null)
    {
        var name = "cetox-admin-" + Guid.NewGuid().ToString("N");
        using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
        var start = new ProcessStartInfo(exe) { UseShellExecute = false };
        start.ArgumentList.Add(mode);
        start.ArgumentList.Add(name);
        if (hash is not null) start.ArgumentList.Add(hash);
        if (extra is not null) start.ArgumentList.Add(extra);
        using var helper = Process.Start(start)!;
        var messages = new List<AdminProtocol.Message>();
        var logged = new List<string>();
        var connect = server.WaitForConnectionAsync();
        Task.WaitAny([connect, helper.WaitForExitAsync()], TimeSpan.FromSeconds(60)); // a refused command line ends at once
        if (connect.IsCompletedSuccessfully)
        {
            using var reader = new StreamReader(server, new UTF8Encoding(false));
            using var writer = new StreamWriter(server, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            if (plan is not null) writer.WriteLine(AdminProtocol.Write(new("plan", Convert.ToBase64String(plan))));
            while (reader.ReadLine() is { } line)
            {
                if (AdminProtocol.Read(line) is not { } m) continue;
                messages.Add(m);
                if (m.T == "log")
                {
                    if (logWorks) logged.Add(m.Data!);
                    writer.WriteLine(AdminProtocol.Write(new(logWorks ? "ok" : "no")));
                }
                if (m.T is "done" or "refused") break;
            }
        }
        Assert.True(helper.WaitForExit(60_000), "the helper ended");
        return new Talk(helper.ExitCode, messages, logged);
    }

    /// <summary>One clean run as the window does it: the helper lists, then gets the plan made from its list on the same
    /// pipe. A null plan closes the pipe instead, as Back does.</summary>
    private static Talk Clean(string exe, Func<IReadOnlyList<PlannedFile>, CleanupPlan?> plan, bool logWorks = true, string? extra = null)
    {
        var name = "cetox-admin-" + Guid.NewGuid().ToString("N");
        var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
        var messages = new List<AdminProtocol.Message>();
        var logged = new List<string>();
        Process? helper = null;
        try
        {
            var start = new ProcessStartInfo(exe) { UseShellExecute = false };
            start.ArgumentList.Add("--admin-clean");
            start.ArgumentList.Add(name);
            if (extra is not null) start.ArgumentList.Add(extra);
            helper = Process.Start(start)!;
            var connect = server.WaitForConnectionAsync();
            Task.WaitAny([connect, helper.WaitForExitAsync()], TimeSpan.FromSeconds(60)); // a refused command line ends at once
            if (connect.IsCompletedSuccessfully)
            {
                var reader = new StreamReader(server, new UTF8Encoding(false), false, 1024, leaveOpen: true);
                var writer = new StreamWriter(server, new UTF8Encoding(false), 1024, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
                while (reader.ReadLine() is { } line)
                {
                    if (AdminProtocol.Read(line) is not { } m) continue;
                    messages.Add(m);
                    if (m.T == "list")
                    {
                        if (plan(AdminProtocol.FilesFrom(m.Data)!) is not { } approved) break;
                        writer.WriteLine(AdminProtocol.Write(new("plan", Convert.ToBase64String(AdminProtocol.PlanBytes(approved)))));
                    }
                    if (m.T == "log")
                    {
                        if (logWorks) logged.Add(m.Data!);
                        writer.WriteLine(AdminProtocol.Write(new(logWorks ? "ok" : "no")));
                    }
                    if (m.T is "done" or "refused") break;
                }
            }
            server.Dispose(); // the window went away
            Assert.True(helper.WaitForExit(60_000), "the helper ended");
            return new Talk(helper.ExitCode, messages, logged);
        }
        finally
        {
            server.Dispose();
            helper?.Dispose();
        }
    }

    private static Talk ListOnly(string exe, string? extra = null) => Clean(exe, _ => null, extra: extra);

    private static string Make(string path, int bytes, DateTime when)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
        File.SetCreationTimeUtc(path, when);
        File.SetLastWriteTimeUtc(path, when);
        return path;
    }

    private static CleanupPlan Plan(params PlannedFile[] files) =>
        new(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.Permanent, null, files, DateTimeOffset.Now, Confirmed: true);

    private static PlannedFile Planned(string path, string root, string? listed = null) =>
        new(listed ?? path, new FileInfo(path).Length, Later(File.GetLastWriteTimeUtc(path), File.GetCreationTimeUtc(path)), "windows-temp", root);

    private static PlannedFile Of(IReadOnlyList<PlannedFile> list, string path) => list.Single(f => f.Path.Equals(path, StringComparison.OrdinalIgnoreCase));

    private static string? Refusal(Talk t) => t.Messages.SingleOrDefault(m => m.T == "refused")?.Data;

    private static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;

    private static IReadOnlyList<PlannedFile> Listed(Talk t) => AdminProtocol.FilesFrom(t.Messages.First(m => m.T == "list").Data)!;

    /// <summary>An entry for all users (FR-14 through the helper): turned off and on with Windows' own switch under
    /// HKLM; a job naming an entry that is not on the PC's list is refused. Only the test's own entry is touched.</summary>
    [ScreenFact]
    public void The_helper_turns_an_entry_for_everyone_off_and_on()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        var name = "QzvCetoxTestEveryone" + Guid.NewGuid().ToString("N")[..6];
        var lm = Microsoft.Win32.Registry.LocalMachine; // the shared root key: never disposed
        try
        {
            using (var key = lm.CreateSubKey(run, writable: true)) key.SetValue(name, @"C:\Windows\System32\notepad.exe");
            byte? First()
            {
                using var key = lm.OpenSubKey(approved);
                return (key?.GetValue(name) as byte[])?[0];
            }
            Talk Job(bool on, params string[] keys)
            {
                var bytes = AdminProtocol.Bytes(new Cetox.Core.Startup.StartupJob(on, [.. keys.Select(k => new Cetox.Core.Startup.StartupRef(k, Cetox.Core.Startup.StartupSource.RegistryRun, false))]));
                return Run(exe, "--admin-startup", AdminProtocol.Hash(bytes), bytes);
            }
            var off = Job(on: false, name);
            output.WriteLine("off: " + string.Join(" | ", off.Messages.Select(m => m.T + " " + m.Data)));
            Assert.Equal(0, off.ExitCode);
            Assert.Equal((byte)0x03, First());
            Assert.Contains(off.Logged, l => l.Contains("startup-off", StringComparison.Ordinal));
            Assert.Equal(0, Job(on: true, name).ExitCode);
            Assert.Equal((byte)0x02, First());
            var unknown = Job(on: false, name + "-not-there");
            Assert.Equal(3, unknown.ExitCode);
            Assert.Equal((byte)0x02, First());
            var some = Job(on: false, name + "-not-there", name); // one is gone meanwhile: named, and the other is switched (APP-01)
            Assert.Equal((byte)0x03, First());
            Assert.Contains("\"gone\"", some.Messages.Single(m => m.T == "result").Data, StringComparison.Ordinal);
        }
        finally
        {
            using (var key = lm.OpenSubKey(run, writable: true)) key?.DeleteValue(name, throwOnMissingValue: false);
            using (var key = lm.OpenSubKey(approved, writable: true)) key?.DeleteValue(name, throwOnMissingValue: false);
        }
    }

    /// <summary>Program Files leftovers (Q46 A): the helper finds the folder itself, moves its files to the Recycle Bin
    /// only, and refuses a folder it did not find (here: Common Files) or any other way.</summary>
    [ScreenFact]
    public void The_helper_moves_a_program_leftover_to_the_Recycle_Bin_only()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var folder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "QzvGoneTool" + Guid.NewGuid().ToString("N")[..6]);
        var old = DateTime.UtcNow.AddDays(-400);
        try
        {
            var big = Path.Join(folder, "data.bin");
            Directory.CreateDirectory(folder);
            using (var f = File.Create(big)) f.SetLength(AdminCatalog.ProgramLeftoverMin + 1);
            File.SetCreationTimeUtc(big, old);
            File.SetLastWriteTimeUtc(big, old);
            Directory.SetCreationTimeUtc(folder, old);
            // As an installer run through Windows' prompt leaves it: owned by Administrators, no rights for this account
            // itself (the CI account runs without the prompt, so its folders are its own). A folder this account could
            // change is never offered (review 0.9, 2).
            var dir = new DirectoryInfo(folder);
            var acl = dir.GetAccessControl();
            acl.SetOwner(new System.Security.Principal.SecurityIdentifier("S-1-5-32-544"));
            acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: true);
            dir.SetAccessControl(acl);
            acl = dir.GetAccessControl();
            using (var me = System.Security.Principal.WindowsIdentity.GetCurrent()) acl.PurgeAccessRules(me.User!);
            dir.SetAccessControl(acl);
            var check = dir.GetAccessControl();
            output.WriteLine("owner: " + check.GetOwner(typeof(System.Security.Principal.SecurityIdentifier)));
            foreach (System.Security.AccessControl.FileSystemAccessRule r in check.GetAccessRules(true, true, typeof(System.Security.Principal.SecurityIdentifier)))
                output.WriteLine($"ace: {r.IdentityReference} {r.AccessControlType} {r.FileSystemRights} ({(int)r.FileSystemRights:X}) inh={r.InheritanceFlags} prop={r.PropagationFlags}");
            var listed = Listed(ListOnly(exe)).Where(f => f.PlaceId == AdminCatalog.ProgramLeftovers).ToList();
            output.WriteLine("leftovers: " + string.Join(" | ", listed.Select(f => f.Root).Distinct()));
            var all = Listed(ListOnly(exe));
            output.WriteLine("files listed: " + all.Count);
            var file = Assert.Single(listed, f => f.Path.Equals(big, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(folder, file.Root, ignoreCase: true);

            CleanupPlan Leftover(RemoveWay way, PlannedFile f) => new(CleanupPlan.NewId(DateTimeOffset.Now), way, null, [f], DateTimeOffset.Now, Confirmed: true);
            Assert.Equal(3, Clean(exe, list => Leftover(RemoveWay.Permanent, Of(list, big))).ExitCode);
            var common = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), "x.dll");
            Assert.Equal(3, Clean(exe, list => Leftover(RemoveWay.RecycleBin, Of(list, big) with { Path = common, Root = Path.GetDirectoryName(common)! })).ExitCode);
            Assert.True(File.Exists(big));

            var done = Clean(exe, list => Leftover(RemoveWay.RecycleBin, Of(list, big)));
            output.WriteLine("recycle: " + string.Join(" | ", done.Logged));
            Assert.Equal(0, done.ExitCode);
            Assert.False(File.Exists(big));
            Assert.Equal(AdminCatalog.ProgramLeftoverMin + 1, new FileInfo(Assert.Single(Cetox.Tests.Shared.RealBin.From(big))).Length); // NEV-05
            Assert.Equal(Outcome.Done, ActionLogFormat.Parse(done.Logged).Single(l => l.Type == "finished").Results!.Single().Outcome);
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    // Requirement: NEV-10, ADM-04
    [ScreenFact]
    public void The_helper_lists_deletes_exactly_the_approved_files_and_refuses_anything_else()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var id = Guid.NewGuid().ToString("N")[..8];
        // Not named after a running program (such as Cetox itself): such a sub-folder is left alone as in use (Q49 A).
        var folder = Path.Join(WinTemp, "qzv-admin-test-" + id);
        var outside = Path.Join(Path.GetTempPath(), "qzv-admin-victim-" + id);
        var old = DateTime.UtcNow.AddDays(-3);
        try
        {
            var a = Make(Path.Join(folder, "a.tmp"), 100, old);
            var b = Make(Path.Join(folder, "b.tmp"), 200, old);
            var fresh = Make(Path.Join(folder, "fresh.tmp"), 300, DateTime.UtcNow);
            Directory.SetCreationTimeUtc(folder, old);

            // A sub-folder with a fresh file is in use as a whole; without it, its old files are listed.
            Assert.DoesNotContain(Listed(ListOnly(exe)), f => f.Path.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
            File.Delete(fresh);
            Directory.SetLastWriteTimeUtc(folder, old);
            var list = ListOnly(exe); // and the pipe closed without a plan, as Back does: nothing changed
            Assert.Equal(0, list.ExitCode);
            Assert.Contains(Listed(list), f => f.Path.Equals(a, StringComparison.OrdinalIgnoreCase) && f.Root.Equals(WinTemp, StringComparison.OrdinalIgnoreCase));

            Assert.True(File.Exists(a) && File.Exists(b));

            // A plan with a file the helper did not list, or listed otherwise: the whole plan is refused (review X-03).
            var victim = Make(Path.Join(outside, "victim.txt"), 50, old);
            foreach (var stranger in new[] { Planned(victim, outside), Planned(victim, WinTemp) })
            {
                var mixed = Clean(exe, l => Plan(Of(l, a), stranger));
                Assert.Equal(3, mixed.ExitCode);
                Assert.Equal("a file is not on the list made for this review", Cetox.Core.Texts.English.ReasonWords(Refusal(mixed)!));
            }
            Assert.Equal(3, Clean(exe, l => Plan(Of(l, a) with { Size = 1 })).ExitCode);
            Assert.True(File.Exists(a) && File.Exists(victim));

            // A listed folder swapped for a link to somewhere else while the user decides: the file behind it is left alone.
            var swapped = Path.Join(folder, "swap");
            var moved = Path.Join(folder, "moved-away");
            Make(Path.Join(swapped, "victim.txt"), 50, old);
            Directory.SetCreationTimeUtc(swapped, old);
            Directory.SetLastWriteTimeUtc(swapped, old);
            Directory.SetLastWriteTimeUtc(folder, old);
            var linked = Clean(exe, l =>
            {
                var file = Of(l, Path.Join(swapped, "victim.txt"));
                Directory.Move(swapped, moved);
                Directory.CreateSymbolicLink(swapped, outside); // the runner is an administrator, so this is allowed
                Directory.SetLastWriteTimeUtc(folder, old);
                return Plan(file);
            });
            output.WriteLine($"link: exit {linked.ExitCode}, {Refusal(linked)} " + string.Join(" | ", linked.Logged));
            Assert.True(File.Exists(victim), "a file reached through a link is never deleted");
            Directory.Delete(swapped);
            Directory.Delete(moved, true);
            Directory.SetLastWriteTimeUtc(folder, old);

            // A program started using the folder while the user decides: nothing in it goes (review X-10).
            var fresh2 = Path.Join(folder, "fresh2.tmp");
            var busy = Clean(exe, l => { File.WriteAllText(fresh2, "x"); return Plan(Of(l, a)); });
            Assert.Equal(3, busy.ExitCode);
            Assert.True(File.Exists(a));
            File.Delete(fresh2);
            Directory.SetLastWriteTimeUtc(folder, old);

            // No log, no action: nothing is deleted when the window cannot write the log line.
            Clean(exe, l => Plan(Of(l, a), Of(l, b)), logWorks: false);
            Assert.True(File.Exists(a) && File.Exists(b), "nothing deleted without the log line");

            // The approved plan: both files deleted; the log lines came back through the pipe.
            var done = Clean(exe, l => Plan(Of(l, a), Of(l, b)));
            output.WriteLine("done: " + string.Join(" | ", done.Logged));
            Assert.Equal(0, done.ExitCode);
            Assert.False(File.Exists(a) || File.Exists(b));
            var finished = ActionLogFormat.Parse(done.Logged).Single(l => l.Type == "finished");
            Assert.All(finished.Results!, r => Assert.Equal(Outcome.Done, r.Outcome));

            // No answer in time: the helper gives the rights back by itself, nothing changed.
            using (var server = new NamedPipeServerStream("cetox-admin-" + id + id + id + id, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly))
            {
                var slow = new ProcessStartInfo(exe, "--admin-clean cetox-admin-" + id + id + id + id) { UseShellExecute = false };
                slow.Environment["CETOX_UI_TEST"] = "1";
                slow.Environment["CETOX_TEST_ADMIN_WAIT"] = "2";
                using var waiting = Process.Start(slow)!;
                server.WaitForConnection();
                using var reader = new StreamReader(server, new UTF8Encoding(false), false, 1024, leaveOpen: true);
                Assert.Equal("list", AdminProtocol.Read(reader.ReadLine())?.T);
                Assert.True(waiting.WaitForExit(30_000), "the helper did not end by itself");
                Assert.Equal(6, waiting.ExitCode);
            }

            // A command line of another form: refused at once.
            using var bad = Process.Start(new ProcessStartInfo(exe, "--admin-clean not-a-pipe") { UseShellExecute = false })!;
            Assert.True(bad.WaitForExit(30_000));
            Assert.Equal(5, bad.ExitCode);
            // The window's account on the command line must be a user's SID (D-056), never a group or anything else.
            var group = ListOnly(exe, "S-1-5-32-544");
            Assert.Equal(5, group.ExitCode);
            Assert.Equal(0, ListOnly(exe, System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value).ExitCode);
        }
        finally
        {
            // The link first and on its own, so that nothing behind it is ever deleted.
            var link = new DirectoryInfo(Path.Join(folder, "swap"));
            try { if (link.Exists && link.LinkTarget is not null) link.Delete(); } catch (IOException) { }
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            try { Directory.Delete(outside, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
