using System.Diagnostics;

namespace Cetox.App;

/// <summary>Opens a public web page in the user's browser, only on a click and only an https address made by
/// <see cref="Cetox.Core.Updates.ProjectLinks"/> (D-063). False when there is none or Windows could not open it.</summary>
public static class Links
{
    public static bool Open(string? url)
    {
        return url is not null && url.StartsWith("https://", StringComparison.Ordinal) && Start(url);
    }

    /// <summary>Opens a text file that belongs to Cetox and lies beside its program file, in the user's text program.</summary>
    public static bool OpenOwnText(string name)
    {
        var file = System.IO.Path.Join(AppContext.BaseDirectory, name);
        return name.EndsWith(".txt", StringComparison.Ordinal) && System.IO.File.Exists(file) && Start(file);
    }

    /// <summary>Windows' own page for startup apps: Store apps can only be switched there (APP-03).</summary>
    public static bool OpenStartupSettings() => Start("ms-settings:startupapps");

    private static bool Start(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("links", "could not open the page", ex);
            return false;
        }
    }
}
