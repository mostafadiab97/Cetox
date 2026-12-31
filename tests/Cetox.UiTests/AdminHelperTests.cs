using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using Cetox.Core.Actions;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.UiTests;

/// <summary>
/// The administrator helper of the real program file (FR-16, 0.9 plan section 6), talked to like the Cetox window does.
/// The CI runner is an administrator without a prompt, so the helper is started directly. Refusals: a plan changed
/// after approval, a file outside the fixed list, a link inside Windows' temporary folder, no log line. Only files and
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
            Talk Job(bool on, string key)
            {
                var bytes = AdminProtocol.Bytes(new Cetox.Core.Startup.StartupJob(on, [new(key, Cetox.Core.Startup.StartupSource.RegistryRun, false)]));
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
            var listed = Listed(Run(exe, "--admin-list", null, null)).Where(f => f.PlaceId == AdminCatalog.ProgramLeftovers).ToList();
            output.WriteLine("leftovers: " + string.Join(" | ", listed.Select(f => f.Root).Distinct()));
            var all = Listed(Run(exe, "--admin-list", null, null));
            output.WriteLine("files listed: " + all.Count);
            var file = Assert.Single(listed, f => f.Path.Equals(big, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(folder, file.Root, ignoreCase: true);

            CleanupPlan Leftover(RemoveWay way, PlannedFile f) => new(CleanupPlan.NewId(DateTimeOffset.Now), way, null, [f], DateTimeOffset.Now, Confirmed: true);
            var permanent = AdminProtocol.PlanBytes(Leftover(RemoveWay.Permanent, file));
            Assert.Equal(3, Run(exe, "--admin-batch", AdminProtocol.Hash(permanent), permanent).ExitCode);
            var common = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles), "x.dll");
            var shared = AdminProtocol.PlanBytes(Leftover(RemoveWay.RecycleBin, file with { Path = common, Root = Path.GetDirectoryName(common)! }));
            Assert.Equal(3, Run(exe, "--admin-batch", AdminProtocol.Hash(shared), shared).ExitCode);
            Assert.True(File.Exists(big));

            var recycle = AdminProtocol.PlanBytes(Leftover(RemoveWay.RecycleBin, file));
            var done = Run(exe, "--admin-batch", AdminProtocol.Hash(recycle), recycle);
            output.WriteLine("recycle: " + string.Join(" | ", done.Logged));
            Assert.Equal(0, done.ExitCode);
            Assert.False(File.Exists(big));
            Assert.Equal(Outcome.Done, ActionLogFormat.Parse(done.Logged).Single(l => l.Type == "finished").Results!.Single().Outcome);
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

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
            Assert.DoesNotContain(Listed(Run(exe, "--admin-list", null, null)), f => f.Path.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
            File.Delete(fresh);
            Directory.SetLastWriteTimeUtc(folder, old);
            var list = Run(exe, "--admin-list", null, null);
            Assert.Equal(0, list.ExitCode);
            Assert.Contains(Listed(list), f => f.Path.Equals(a, StringComparison.OrdinalIgnoreCase) && f.Root.Equals(WinTemp, StringComparison.OrdinalIgnoreCase));

            // A plan changed after approval: refused, nothing touched.
            var plan = AdminProtocol.PlanBytes(Plan(Planned(a, WinTemp)));
            var otherHash = AdminProtocol.Hash(AdminProtocol.PlanBytes(Plan(Planned(b, WinTemp))));
            var changed = Run(exe, "--admin-batch", otherHash, plan);
            Assert.Equal(3, changed.ExitCode);
            Assert.Equal("the plan was changed after your approval", changed.Messages.Single(m => m.T == "refused").Data);
            Assert.True(File.Exists(a));

            // A file outside the fixed list in an otherwise good plan: the whole plan is refused.
            var victim = Make(Path.Join(outside, "victim.txt"), 50, old);
            var mixed = AdminProtocol.PlanBytes(Plan(Planned(a, WinTemp), Planned(victim, outside)));
            Assert.Equal(3, Run(exe, "--admin-batch", AdminProtocol.Hash(mixed), mixed).ExitCode);
            Assert.True(File.Exists(a) && File.Exists(victim));

            // A link inside Windows' temporary folder that points outside: the file behind it is left alone.
            var link = Path.Join(folder, "link");
            Directory.CreateSymbolicLink(link, outside); // the runner is an administrator, so this is allowed
            var linkPlan = AdminProtocol.PlanBytes(Plan(Planned(victim, WinTemp, listed: Path.Join(link, "victim.txt"))));
            var linked = Run(exe, "--admin-batch", AdminProtocol.Hash(linkPlan), linkPlan);
            output.WriteLine("link: " + string.Join(" | ", linked.Logged));
            Assert.Equal(0, linked.ExitCode);
            Assert.True(File.Exists(victim), "a file reached through a link is never deleted");
            Directory.Delete(link);

            // No log, no action: nothing is deleted when the window cannot write the log line.
            var good = AdminProtocol.PlanBytes(Plan(Planned(a, WinTemp), Planned(b, WinTemp)));
            Run(exe, "--admin-batch", AdminProtocol.Hash(good), good, logWorks: false);
            Assert.True(File.Exists(a) && File.Exists(b), "nothing deleted without the log line");

            // The approved plan: both files deleted; the log lines came back through the pipe.
            var done = Run(exe, "--admin-batch", AdminProtocol.Hash(good), good);
            output.WriteLine("done: " + string.Join(" | ", done.Logged));
            Assert.Equal(0, done.ExitCode);
            Assert.False(File.Exists(a) || File.Exists(b));
            var finished = ActionLogFormat.Parse(done.Logged).Single(l => l.Type == "finished");
            Assert.All(finished.Results!, r => Assert.Equal(Outcome.Done, r.Outcome));

            // A command line of another form: refused at once.
            using var bad = Process.Start(new ProcessStartInfo(exe, "--admin-batch not-a-pipe 00") { UseShellExecute = false })!;
            Assert.True(bad.WaitForExit(30_000));
            Assert.Equal(5, bad.ExitCode);
            // The window's account on the command line must be a user's SID (D-056), never a group or anything else.
            var group = Run(exe, "--admin-list", null, null, extra: "S-1-5-32-544");
            Assert.Equal(5, group.ExitCode);
            Assert.Equal(0, Run(exe, "--admin-list", null, null, extra: System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value).ExitCode);
        }
        finally
        {
            try { if (Directory.Exists(Path.Join(folder, "link"))) Directory.Delete(Path.Join(folder, "link")); } catch (IOException) { }
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            try { Directory.Delete(outside, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
