using System.Diagnostics;

namespace Cetox.App;

/// <summary>Opens a public web page in the user's browser, only on a click and only an https address made by
/// <see cref="Cetox.Core.Updates.ProjectLinks"/> (D-063). False when there is none or Windows could not open it.</summary>
public static class Links
{
    public static bool Open(string? url)
    {
        if (url is null || !url.StartsWith("https://", StringComparison.Ordinal)) return false;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("links", "could not open the page", ex);
            return false;
        }
    }
}
