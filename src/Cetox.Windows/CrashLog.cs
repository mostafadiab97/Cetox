using System.Text;

namespace Cetox.Windows;

/// <summary>
/// A crash never passes silently (owner's 0.5.0 test, inbox 19): an error nobody caught is written to
/// %LOCALAPPDATA%\Cetox\crash.log (time, version, the error and where it happened), and a marker tells the next start to
/// say that Cetox closed unexpectedly. The file stays on this PC; nothing is sent anywhere. It keeps the newest records
/// only (about 1 MB).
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
            var record = new StringBuilder()
                .Append("=== ").Append(now.ToString("yyyy-MM-dd HH:mm:ss zzz", System.Globalization.CultureInfo.InvariantCulture))
                .Append(" · Cetox ").Append(version).Append(closing ? " · closed" : " · shown and kept open").AppendLine()
                .AppendLine(error.ToString()).AppendLine().ToString();
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > MaxBytes)
            {
                var text = File.ReadAllText(FilePath);
                File.WriteAllText(FilePath, text[(text.Length / 2)..]); // keep the newer half
            }
            File.AppendAllText(FilePath, record);
            if (closing) File.WriteAllText(Marker, now.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
    }

    /// <summary>The last crash not yet told to the user: when, and its record (for "Copy details"). Told once: the marker
    /// goes. Null when there is none.</summary>
    public (DateTimeOffset When, string Details)? TakeUnseen()
    {
        try
        {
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
