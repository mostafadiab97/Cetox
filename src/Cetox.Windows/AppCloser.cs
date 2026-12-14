using System.ComponentModel;
using System.Diagnostics;
using Cetox.Core.Actions;
using Cetox.Core.Processes;

namespace Cetox.Windows;

/// <summary>
/// Closes a heavy app the normal way (FR-14, Q44 A, D-052): each of its main windows in this user's session is asked to
/// close, exactly as clicking its X, so the app can save or ask. Cetox never ends a program by force. "Start again" opens
/// the app's own program file (never a command shell or script host, L-01). Both are written to the action log first.
/// </summary>
public static class AppCloser
{
    /// <param name="Asked">Windows asked to close.</param>
    /// <param name="StillOpen">Of those, processes still running after the wait (asking to save, or more windows).</param>
    public sealed record Result(string Name, int Asked, int StillOpen, bool Logged);

    public static async Task<Result> CloseAsync(string name, IActionLog log, TimeSpan wait)
    {
        if (AppCloseRules.NeverClose(name)) return new(name, 0, 0, Logged: true);
        if (!log.Append(ActionLogFormat.Note("app-close", "app-" + DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture), DateTimeOffset.Now, [name])))
            return new(name, 0, 0, Logged: false); // no line, no action
        using var self = Process.GetCurrentProcess();
        var asked = new List<int>();
        foreach (var p in Process.GetProcessesByName(name))
            using (p)
            {
                try
                {
                    if (ProcessProbe.HasWindow(p, self.SessionId) && p.CloseMainWindow()) asked.Add(p.Id);
                }
                catch (InvalidOperationException) { } // it ended meanwhile
            }
        var until = DateTime.UtcNow + wait;
        var open = asked.Count;
        while (open > 0 && DateTime.UtcNow < until)
        {
            await Task.Delay(250).ConfigureAwait(false);
            open = asked.Count(StillRunning);
        }
        return new(name, asked.Count, open, Logged: true);
    }

    private static bool StillRunning(int id)
    {
        try
        {
            using var p = Process.GetProcessById(id);
            return !p.HasExited;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception) { return false; }
    }

    /// <summary>Opens the app's own program file again. Null when started; otherwise why not.</summary>
    public static string? StartAgain(string programPath, IActionLog log)
    {
        if (AppCloseRules.NeverStart(programPath) || !File.Exists(programPath)) return "not-allowed";
        if (!log.Append(ActionLogFormat.Note("app-start", "app-" + DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture), DateTimeOffset.Now, [Path.GetFileName(programPath)])))
            return "log";
        try
        {
            using var started = Process.Start(new ProcessStartInfo(programPath) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programPath)! });
            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return ex.Message;
        }
    }
}
