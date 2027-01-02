using System.Runtime.InteropServices;
using Cetox.Core.Status;

namespace Cetox.Windows;

/// <summary>A drive's BitLocker state as Explorer shows it (shell property "System.Volume.BitLockerProtection"; the WMI
/// class needs administrator rights). Used by Windows status and by the holding area's encryption warning (D-060).</summary>
public static class Encryption
{
    /// <summary>Screen tests only (CETOX_UI_TEST=1 with CETOX_TEST_ENCRYPTED "C:=on;D:=off"): the test runner has no
    /// encrypted drive, and the warning card is to be seen in every colour mode (D-068).</summary>
    private static OnOff? Pretended(string drive)
    {
        if (Environment.GetEnvironmentVariable("CETOX_UI_TEST") != "1" || Environment.GetEnvironmentVariable("CETOX_TEST_ENCRYPTED") is not { } all) return null;
        foreach (var one in all.Split(';'))
            if (one.Split('=') is [var name, var state] && name.Equals(drive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                return state == "on" ? OnOff.On : OnOff.Off;
        return null;
    }

    /// <summary>The drive Windows is on, "C:" on nearly every PC (review R-15).</summary>
    public static string WindowsDrive { get; } =
        Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) is { Length: >= 2 } root ? root[..2].ToUpperInvariant() : "C:";

    /// <summary>The other fixed drives, for Windows status (inbox 72); a locked one cannot be read and says so.</summary>
    public static IReadOnlyList<DriveEncryption> OtherDrives()
    {
        var list = new List<DriveEncryption>();
        foreach (var d in DriveInfo.GetDrives())
        {
            var name = d.Name.TrimEnd('\\');
            if (name.Equals(WindowsDrive, StringComparison.OrdinalIgnoreCase)) continue;
            try { if (d.DriveType == DriveType.Fixed) list.Add(new(name, d.IsReady ? BitLocker(name) : OnOff.Unknown)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // it went away while reading
        }
        return list;
    }

    public static OnOff BitLocker(string drive)
    {
        if (Pretended(drive) is { } pretended) return pretended;
        try
        {
            var type = Type.GetTypeFromProgID("Shell.Application");
            if (type is null) return OnOff.Unknown;
            dynamic shell = Activator.CreateInstance(type)!;
            try
            {
                var item = shell.NameSpace(17).ParseName(drive.TrimEnd('\\') + "\\"); // 17 = This PC
                object? value = item?.ExtendedProperty("System.Volume.BitLockerProtection");
                return value is int v ? v switch { 1 or 3 => OnOff.On, 2 => OnOff.Off, _ => OnOff.Unknown } : OnOff.Unknown;
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return OnOff.Unknown;
        }
    }
}
