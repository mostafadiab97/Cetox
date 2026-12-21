using System.Runtime.InteropServices;

namespace Cetox.Windows;

/// <summary>
/// One Cetox window per Windows account (review R-08): two windows would share settings and space history with the
/// last one to save winning. The first start holds a named mutex for the account; a later start hands over (a "--scan"
/// folder through a small file in Cetox's own folder), lets the first window come to the front, and ends.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _show;
    private readonly string _forward;

    private SingleInstance(string sid, TimeSpan wait)
    {
        var name = @"Local\CetoxPC-" + sid;
        _mutex = new Mutex(initiallyOwned: false, name + "-one");
        try { First = _mutex.WaitOne(wait); }
        catch (AbandonedMutexException) { First = true; } // the first Cetox ended without letting go: this one is first now
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, name + "-show");
        _forward = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "forward-scan.txt");
    }

    /// <summary>Waits up to <paramref name="wait"/> for a Cetox that is just closing (a restart, an update).</summary>
    public static SingleInstance Take(TimeSpan wait) => new(HoldingStore.CurrentSid(), wait);

    public bool First { get; }

    /// <summary>A later start: the folder to scan (if any) goes to the first window, which is asked to come forward.</summary>
    public void HandOver(string? scanFolder)
    {
        try
        {
            if (scanFolder is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_forward)!);
                File.WriteAllText(_forward, scanFolder);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        AllowSetForegroundWindow(-1); // ASFW_ANY: the first window may take the front when it is asked
        _show.Set();
    }

    /// <summary>The first window: called on a background thread each time a later start asks; with its folder, if any.
    /// A folder left from an earlier hand-over that was never read is dropped first (review 0.12, 10).</summary>
    public void Listen(Action<string?> show)
    {
        try { File.Delete(_forward); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var thread = new Thread(() =>
        {
            while (true)
            {
                try { _show.WaitOne(); }
                catch (ObjectDisposedException) { return; }
                string? folder = null;
                try
                {
                    if (File.Exists(_forward))
                    {
                        folder = File.ReadAllText(_forward).Trim();
                        File.Delete(_forward);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                show(string.IsNullOrEmpty(folder) ? null : folder);
            }
        }) { IsBackground = true, Name = "Cetox single instance" };
        thread.Start();
    }

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (First)
            try { _mutex.ReleaseMutex(); } catch (ApplicationException) { } // released by its own thread only; Windows does it at exit
        _mutex.Dispose();
        _show.Dispose();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int processId);
}
