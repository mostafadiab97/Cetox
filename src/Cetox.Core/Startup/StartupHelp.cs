namespace Cetox.Core.Startup;

public enum StartupHelp { Security, Sound, Touchpad, CloudFiles, StartsWhenOpened }

/// <summary>
/// What a well-known startup app is for (APP-04): by the name of its program file, and only for names on this list; nothing
/// about the others. "Leave it on" is said only about a program in a Windows or program folder: any file can carry a
/// trusted name, and advice to keep one must never go to such a copy.
/// </summary>
public static class StartupGuide
{
    private static readonly Dictionary<string, StartupHelp> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SecurityHealthSystray.exe"] = StartupHelp.Security,
        ["RtkAudUService64.exe"] = StartupHelp.Sound,
        ["RtkNGUI64.exe"] = StartupHelp.Sound,
        ["RAVCpl64.exe"] = StartupHelp.Sound,
        ["WavesSvc64.exe"] = StartupHelp.Sound,
        ["SynTPEnh.exe"] = StartupHelp.Touchpad,
        ["ETDCtrl.exe"] = StartupHelp.Touchpad,
        ["OneDrive.exe"] = StartupHelp.CloudFiles,
        ["Dropbox.exe"] = StartupHelp.CloudFiles,
        ["GoogleDriveFS.exe"] = StartupHelp.CloudFiles,
        ["iCloudServices.exe"] = StartupHelp.CloudFiles,
        ["Spotify.exe"] = StartupHelp.StartsWhenOpened,
        ["Discord.exe"] = StartupHelp.StartsWhenOpened,
        ["steam.exe"] = StartupHelp.StartsWhenOpened,
        ["EpicGamesLauncher.exe"] = StartupHelp.StartsWhenOpened,
        ["Slack.exe"] = StartupHelp.StartsWhenOpened,
        ["Zoom.exe"] = StartupHelp.StartsWhenOpened,
        ["Skype.exe"] = StartupHelp.StartsWhenOpened,
        ["iTunesHelper.exe"] = StartupHelp.StartsWhenOpened,
    };

    public static StartupHelp? For(StartupItem item)
    {
        if (!item.FileExists || item.ExecutablePath is not { } path || Actions.SafetyGuard.Normal(path) is not { } full) return null;
        if (!Known.TryGetValue(full[(full.LastIndexOf('\\') + 1)..], out var help)) return null;
        if (help is StartupHelp.StartsWhenOpened or StartupHelp.CloudFiles) return help;
        var folders = full.Split('\\');
        return folders.Length > 3 && (folders[1].Equals("Windows", StringComparison.OrdinalIgnoreCase) || folders[1].StartsWith("Program Files", StringComparison.OrdinalIgnoreCase))
            ? help : null;
    }
}
