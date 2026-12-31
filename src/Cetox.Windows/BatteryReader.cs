using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Cetox.Core.Status;
using Microsoft.Win32.SafeHandles;

namespace Cetox.Windows;

/// <summary>
/// The capacity of the PC's batteries, new and now, from Windows' documented battery device interface
/// (IOCTL_BATTERY_QUERY_INFORMATION); no administrator rights needed. It replaces the Windows Runtime call used until
/// 0.14.0, which brought a large library under a licence outside D-010 into the program for this one number.
/// </summary>
public static class BatteryReader
{
    private const uint SystemBattery = 0x80000000, RelativeCapacity = 0x40000000, ShortTerm = 0x20000000; // ShortTerm: a UPS
    private const uint Unknown = 0xFFFFFFFF;
    private const int InformationSize = 36;

    /// <summary>All of the PC's own batteries added up; null when there is none or Windows does not say.</summary>
    public static BatteryFacts? Read()
    {
        long design = 0, full = 0;
        foreach (var path in Paths())
        {
            if (Query(path) is not { } b) continue;
            design += b.Design;
            full += b.Full;
        }
        return design is > 0 and <= int.MaxValue && full is > 0 and <= int.MaxValue ? new BatteryFacts((int)design, (int)full) : null;
    }

    /// <summary>BATTERY_INFORMATION: null for a UPS, for capacities in percent only, and for unknown ones.</summary>
    public static (uint Design, uint Full)? Parse(ReadOnlySpan<byte> information)
    {
        if (information.Length < InformationSize) return null;
        var kind = BinaryPrimitives.ReadUInt32LittleEndian(information);
        if ((kind & SystemBattery) == 0 || (kind & (RelativeCapacity | ShortTerm)) != 0) return null;
        var design = BinaryPrimitives.ReadUInt32LittleEndian(information[12..]); // after the kind, the technology and the chemistry
        var full = BinaryPrimitives.ReadUInt32LittleEndian(information[16..]);
        return design is 0 or Unknown || full is 0 or Unknown ? null : (design, full);
    }

    private static (uint Design, uint Full)? Query(string path)
    {
        const uint readWrite = 0xC0000000, share = 3, openExisting = 3, queryTag = 0x294040, queryInformation = 0x294044;
        using var device = CreateFileW(path, readWrite, share, IntPtr.Zero, openExisting, 0, IntPtr.Zero);
        if (device.IsInvalid) return null;
        var tag = new byte[4];
        if (!DeviceIoControl(device, queryTag, new byte[4], 4, tag, 4, out _, IntPtr.Zero) || BitConverter.ToUInt32(tag) == 0) return null; // an empty slot
        var question = new byte[12]; // the tag, "information" (0), no rate
        tag.CopyTo(question, 0);
        var answer = new byte[InformationSize];
        return DeviceIoControl(device, queryInformation, question, question.Length, answer, answer.Length, out var got, IntPtr.Zero) ? Parse(answer.AsSpan(0, got)) : null;
    }

    private static List<string> Paths()
    {
        var paths = new List<string>();
        var battery = new Guid("72631e54-78a4-11d0-bcf7-00aa00b7b32a"); // GUID_DEVCLASS_BATTERY, also its interface
        const uint presentInterfaces = 0x12;
        var set = SetupDiGetClassDevsW(ref battery, IntPtr.Zero, IntPtr.Zero, presentInterfaces);
        if (set == new IntPtr(-1)) return paths;
        try
        {
            for (uint i = 0; i < 16; i++)
            {
                var item = new InterfaceData { Size = Marshal.SizeOf<InterfaceData>() };
                if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref battery, i, ref item)) break;
                SetupDiGetDeviceInterfaceDetailW(set, ref item, IntPtr.Zero, 0, out var size, IntPtr.Zero); // asks for the size only
                if (size is < 6 or > 65536) continue;
                var detail = Marshal.AllocHGlobal((int)size);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6); // the size of its fixed part
                    if (SetupDiGetDeviceInterfaceDetailW(set, ref item, detail, size, out _, IntPtr.Zero) && Marshal.PtrToStringUni(detail + 4) is { Length: > 0 } path)
                        paths.Add(path);
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return paths;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InterfaceData
    {
        public int Size;
        public Guid Class;
        public uint Flags;
        public UIntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevsW(ref Guid classGuid, IntPtr enumerator, IntPtr parent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr device, ref Guid interfaceClass, uint index, ref InterfaceData data);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr set, ref InterfaceData data, IntPtr detail, uint size, out uint needed, IntPtr device);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize, [Out] byte[] output, int outputSize, out int returned, IntPtr overlapped);
}
