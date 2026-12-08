namespace Cetox.Core.Startup;

public enum StartupScope { ThisUser, AllUsers }

public enum StartupSource { RegistryRun, StartupFolder }

/// <summary>A program Windows starts when someone signs in. Read-only in 0.1; turning items off comes in 0.6.</summary>
public sealed record StartupItem(
    string Name,
    string Command,
    string? ExecutablePath,
    StartupScope Scope,
    StartupSource Source,
    bool Enabled,
    string? Publisher,
    string? Description,
    bool FileExists);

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
