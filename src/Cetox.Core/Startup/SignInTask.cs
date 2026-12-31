namespace Cetox.Core.Startup;

/// <summary>Scheduled tasks that start at sign-in (APP-03), read from the task's own XML (Windows' documented format).</summary>
public static class SignInTask
{
    /// <summary>True for the tasks that belong to Windows itself (the folder \Microsoft\Windows): they are not listed.</summary>
    public static bool IsWindowsOwn(string path) => throw new NotImplementedException();

    /// <summary>The entry for the list, or null when the task does not start at this user's sign-in or runs no program.</summary>
    /// <param name="path">The task's full path, for example "\Vendor\Updater"; it becomes the entry's key.</param>
    /// <param name="enabled">Whether Windows has the task switched on.</param>
    /// <param name="isThisUser">Whether a user named in the task (a name or a SID) is the one signed in.</param>
    public static StartupItem? Read(string path, string xml, bool enabled, Func<string, bool> isThisUser) => throw new NotImplementedException();
}
