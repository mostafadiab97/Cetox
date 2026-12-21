using System.Runtime.InteropServices;
using Cetox.Core.Status;

namespace Cetox.Windows;

/// <summary>A drive's BitLocker state as Explorer shows it (shell property "System.Volume.BitLockerProtection"; the WMI
/// class needs administrator rights). Used by Windows status and by the holding area's encryption warning (D-060).</summary>
public static class Encryption
{
    public static OnOff BitLocker(string drive)
    {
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
