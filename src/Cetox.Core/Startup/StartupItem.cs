namespace Cetox.Core.Startup;

public enum StartupScope { ThisUser, AllUsers }

public enum StartupSource { RegistryRun, StartupFolder, StoreApp, ScheduledTask }

/// <summary>A program Windows starts when someone signs in. Turned off and on in 0.9.0 (<see cref="StartupApproval"/>).</summary>
/// <param name="Key">The name Windows keeps its on/off state under: the Run value's name, or the Startup folder file's
/// name with its extension, or a scheduled task's full path.</param>
/// <param name="Wow32">A 32-bit Run entry for all users (state kept under "Run32").</param>
/// <param name="StateKnown">False when Windows' on/off value could not be understood; then <paramref name="Enabled"/> is false.</param>
public sealed record StartupItem(
    string Name,
    string Command,
    string? ExecutablePath,
    StartupScope Scope,
    StartupSource Source,
    bool Enabled,
    string? Publisher,
    string? Description,
    bool FileExists,
    string? Key = null,
    bool Wow32 = false,
    bool StateKnown = true)
{
    /// <summary>Whether Windows has an official switch for it that other programs may use. Store apps have none (APP-03).</summary>
    public bool CanSwitch => Key is not null && Source != StartupSource.StoreApp && StateKnown;
}

/// <summary>The startup list, and the sources that could not be read (never shown as "none", NEV-06).</summary>
public sealed record StartupReading(IReadOnlyList<StartupItem> Items, IReadOnlyList<StartupSource> Unread);

/// <summary>An entry for all users as Cetox asks the administrator helper to switch it: only what identifies it.</summary>
public sealed record StartupRef(string Key, StartupSource Source, bool Wow32);

/// <summary>The approved change for entries of all users (FR-14 through FR-16's prompt): the helper finds each entry
/// again on this PC's own list; one that is not there is "gone", and a job of none is refused.</summary>
public sealed record StartupJob(bool On, IReadOnlyList<StartupRef> Items);

/// <summary>What the helper did with one entry: <paramref name="Why"/> as in StartupSwitch ("unusual", an error, …).</summary>
public sealed record StartupOutcome(string Key, StartupSource Source, bool Wow32, bool Done, string? Why);

public static class StartupCommand
{
    /// <summary>
    /// The program a startup command runs: "\"C:\\A B\\x.exe\" --min" → C:\A B\x.exe; "C:\\x.exe -y" → C:\x.exe.
    /// Environment variables are expanded by the caller (Windows-specific). Returns null when nothing looks like a program.
    /// </summary>
    public static string? ExecutablePath(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        var c = command.Trim();
        if (c.StartsWith('"'))
        {
            var end = c.IndexOf('"', 1);
            return end > 1 ? c[1..end] : null;
        }
        // Unquoted: take up to the first ".exe" (paths may contain spaces), else up to the first space.
        var exe = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exe > 0 && (exe + 4 == c.Length || c[exe + 4] == ' ')) return c[..(exe + 4)];
        var space = c.IndexOf(' ');
        return space > 0 ? c[..space] : c;
    }

    /// <summary>
    /// Windows keeps the on/off state of a startup item in "StartupApproved" as bytes; the first byte is even when the
    /// item is on and odd when the user turned it off (Task Manager → Startup). No value means on.
    /// </summary>
    public static bool IsEnabled(byte[]? approvedValue) => approvedValue is not { Length: > 0 } || (approvedValue[0] & 1) == 0;
}

/// <summary>
/// Turning a startup item off or on (FR-14, 0.6 part of 0.9.0) the way Windows' own Settings → Apps → Startup and Task
/// Manager do it: the item's value under "StartupApproved". The entry itself (Run value, Startup folder file) is never
/// touched, so the user can also undo it from Windows' own screens. Windows writes 12 bytes: the first is 0x02 (on) or
/// 0x03 (off) (0x06/0x07 for 32-bit Run entries), then three zero bytes, then the time it was turned off (FILETIME, UTC).
/// A value Cetox does not recognise is left alone.
/// </summary>
public static class StartupApproval
{
    private static readonly byte[] Known = [0x02, 0x03, 0x06, 0x07];

    /// <summary>The new value, or null when Cetox leaves this one alone (a state it does not recognise).</summary>
    /// <param name="current">The value now (null: none, which Windows reads as on).</param>
    public static byte[]? Set(byte[]? current, bool on, DateTime nowUtc)
    {
        if (current is { Length: > 0 } && (current.Length != 12 || Array.IndexOf(Known, current[0]) < 0)) return null;
        var value = current is { Length: 12 } ? (byte[])current.Clone() : [0x02, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        value[0] = (byte)(on ? value[0] & ~1 : value[0] | 1);
        var time = on ? 0 : nowUtc.ToFileTimeUtc();
        BitConverter.GetBytes(time).CopyTo(value, 4); // little-endian on Windows, as Windows writes it
        return value;
    }
}
