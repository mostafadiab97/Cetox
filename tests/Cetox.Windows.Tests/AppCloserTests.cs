using System.Diagnostics;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Closing an app the normal way and starting it again (FR-14, Q44 A), with a real Notepad.</summary>
public sealed class AppCloserTests : IDisposable
{
    private static readonly string Notepad = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
    private readonly string _logFile = Path.Join(Path.GetTempPath(), "cetox-close-" + Guid.NewGuid().ToString("N")[..8] + ".log");
    private readonly List<Process> _started = [];

    public void Dispose()
    {
        foreach (var p in _started)
            using (p)
                try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } // the test cleans up; Cetox never does this
        // Only when the test began with no Notepad open: any there now was started by it, never the user's own (O T-09).
        foreach (var p in _started.Count == 0 ? [] : Process.GetProcessesByName("notepad"))
            using (p)
                try { p.Kill(); } catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        try { File.Delete(_logFile); } catch (IOException) { }
    }

    /// <summary>A developer PC may lack what the test needs; on CI that is a failure, never a silent pass (T-01).</summary>
    private static void NotOnCi(string why) => Assert.False(Environment.GetEnvironmentVariable("CI") == "true", why);

    [Fact]
    public async Task An_app_with_a_window_is_asked_to_close_and_closes_and_starts_again()
    {
        if (!File.Exists(Notepad) || Process.GetProcessesByName("notepad").Length > 0) { NotOnCi("no Notepad, or one is open already"); return; }
        var p = Process.Start(Notepad);
        _started.Add(p);
        for (var i = 0; i < 40 && p.MainWindowHandle == IntPtr.Zero; i++) { await Task.Delay(250); p.Refresh(); }
        if (p.MainWindowHandle == IntPtr.Zero) { NotOnCi("no desktop"); return; }
        var log = new ActionLogFile(_logFile);
        var result = await AppCloser.CloseAsync("notepad", log, TimeSpan.FromSeconds(10));
        Assert.True(result.Logged);
        Assert.True(result.Asked >= 1);
        Assert.Equal(0, result.StillOpen);
        Assert.True(p.HasExited);
        Assert.Contains(log.ReadAll(), l => l.Contains("\"app-close\"", StringComparison.Ordinal));
        Assert.Null(AppCloser.StartAgain(Notepad, log));
        await Task.Delay(1500);
        Assert.NotEmpty(Process.GetProcessesByName("notepad"));
    }

    [Fact]
    public async Task Windows_own_shell_is_never_asked_and_a_shell_is_never_started()
    {
        var log = new ActionLogFile(_logFile);
        var explorer = await AppCloser.CloseAsync("explorer", log, TimeSpan.FromSeconds(1));
        Assert.Equal(0, explorer.Asked);
        Assert.Empty(log.ReadAll());
        Assert.Equal("not-allowed", AppCloser.StartAgain(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"), log));
        Assert.Empty(log.ReadAll());
    }
}
