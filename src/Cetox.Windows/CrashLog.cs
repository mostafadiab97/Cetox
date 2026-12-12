using System.Text;

namespace Cetox.Windows;

/// <summary>
/// A crash never passes silently (owner's 0.5.0 test, inbox 19): an error nobody caught is written to
/// %LOCALAPPDATA%\Cetox\crash.log (time, version, the error and where it happened), and a marker tells the next start to
/// say that Cetox closed unexpectedly. The file stays on this PC; nothing is sent anywhere. The user name, the PC name
/// and the user folder are replaced by placeholders before anything is written, so "Copy details" can be shared. The
/// newest records are kept (the file is shortened at the next start, never while Cetox is failing).
/// </summary>
public sealed class CrashLog(string folder)
{
    public static CrashLog ForCurrentUser() =>
        new(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox"));

    private const long MaxBytes = 1 << 20;

    public string FilePath => Path.Join(folder, "crash.log");

    private string Marker => Path.Join(folder, "crash.pending");

    /// <summary>Writes the record. <paramref name="closing"/>: Cetox is about to end, so the next start tells the user.
    /// Never throws: it runs while the program is already failing.</summary>
    public void Write(Exception error, string version, bool closing)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var now = DateTimeOffset.Now;
            // The marker first: even if the record cannot be written, the next start says that Cetox closed.
            if (closing) File.WriteAllText(Marker, now.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            var record = new StringBuilder()
                .Append("=== ").Append(now.ToString("yyyy-MM-dd HH:mm:ss zzz", System.Globalization.CultureInfo.InvariantCulture))
                .Append(" · Cetox ").Append(version).Append(closing ? " · closed" : " · shown and kept open").AppendLine()
                .AppendLine(Scrub(error.ToString())).AppendLine().ToString();
            using var file = new FileStream(FilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            file.Write(Encoding.UTF8.GetBytes(record));
        }
        catch (Exception) { } // the last safety net: nothing may escape while the program is already failing
    }

    /// <summary>The user folder, the user name and the PC name replaced by placeholders (P-002: no personal data in
    /// anything that may leave the PC).</summary>
    public static string Scrub(string text)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (profile.Length > 3) text = text.Replace(profile, "<user folder>", StringComparison.OrdinalIgnoreCase);
        foreach (var (name, placeholder) in new[] { (Environment.UserName, "<user>"), (Environment.MachineName, "<pc>") })
            if (name.Length >= 3) text = text.Replace(name, placeholder, StringComparison.OrdinalIgnoreCase);
        return text;
    }

    /// <summary>The last crash not yet told to the user: when, and its record (for "Copy details"). Told once: the marker
    /// goes. Null when there is none. Also shortens a long file to its newer half.</summary>
    public (DateTimeOffset When, string Details)? TakeUnseen()
    {
        try
        {
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes)
            {
                var all = File.ReadAllText(FilePath);
                var cut = all.IndexOf("=== ", all.Length / 2, StringComparison.Ordinal);
                File.WriteAllText(FilePath, cut > 0 ? all[cut..] : all[(all.Length / 2)..]);
            }
            if (!File.Exists(Marker)) return null;
            var when = DateTimeOffset.TryParse(File.ReadAllText(Marker), System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var w) ? w : File.GetLastWriteTime(Marker);
            File.Delete(Marker);
            var text = File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
            var last = text.LastIndexOf("=== ", StringComparison.Ordinal);
            return (when, last >= 0 ? text[last..].Trim() : "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
