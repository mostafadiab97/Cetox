using System.Xml;
using System.Xml.Linq;

namespace Cetox.Core.Startup;

/// <summary>Scheduled tasks that start at sign-in (APP-03), read from the task's own XML (Windows' documented format).</summary>
public static class SignInTask
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
    public const string WindowsFolder = @"\Microsoft\Windows";

    /// <summary>True for the tasks that belong to Windows itself (the folder \Microsoft\Windows): they are not listed.</summary>
    public static bool IsWindowsOwn(string path) =>
        path.Equals(WindowsFolder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(WindowsFolder + @"\", StringComparison.OrdinalIgnoreCase);

    /// <summary>The entry for the list, or null when the task does not start at this user's sign-in or runs no program.</summary>
    /// <param name="path">The task's full path, for example "\Vendor\Updater"; it becomes the entry's key.</param>
    /// <param name="enabled">Whether Windows has the task switched on.</param>
    /// <param name="isThisUser">Whether a user named in the task (a name or a SID) is the one signed in.</param>
    public static StartupItem? Read(string path, string xml, bool enabled, Func<string, bool> isThisUser)
    {
        XElement? root;
        try
        {
            // No DOCTYPE and nothing from outside: a task's text can come from any program.
            using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            root = XDocument.Load(reader).Root;
        }
        catch (XmlException) { return null; }

        var users = (root?.Element(Ns + "Triggers")?.Elements(Ns + "LogonTrigger") ?? [])
            .Where(t => !IsFalse(t.Element(Ns + "Enabled")?.Value))
            .Select(t => t.Element(Ns + "UserId")?.Value.Trim())
            .Where(u => string.IsNullOrEmpty(u) || isThisUser(u)).ToList();
        if (users.Count == 0) return null;
        var exec = root!.Element(Ns + "Actions")?.Elements(Ns + "Exec").FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Element(Ns + "Command")?.Value));
        if (exec is null) return null;

        var command = exec.Element(Ns + "Command")!.Value.Trim();
        var arguments = exec.Element(Ns + "Arguments")?.Value.Trim();
        var program = command.Trim('"');
        return new StartupItem(path[(path.LastIndexOf('\\') + 1)..], string.IsNullOrEmpty(arguments) ? command : command + " " + arguments, program,
            users.Any(string.IsNullOrEmpty) ? StartupScope.AllUsers : StartupScope.ThisUser, StartupSource.ScheduledTask, enabled,
            Publisher: null, Description: null, FileExists: true, Key: path);
    }

    private static bool IsFalse(string? value) => value?.Trim() is { } v && (v == "0" || v.Equals("false", StringComparison.OrdinalIgnoreCase));
}
