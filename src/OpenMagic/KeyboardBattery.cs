using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace OpenMagic;

/// <summary>
/// Reads the Magic Keyboard battery level straight from the keyboard's HID battery collection
/// (Battery System page, Absolute State Of Charge), over Bluetooth. No driver needed.
/// Over USB Windows rejects the battery interface descriptor (Code 10), so the level is not available there.
/// </summary>
internal static partial class KeyboardBattery
{
    private const ushort AppleUsbVendor = 0x05AC, AppleBluetoothVendor = 0x004C;
    private const ushort PageGenericDeviceControls = 0x06, UsageBatteryStrength = 0x20;
    private const ushort PageBatterySystem = 0x85, UsageAbsoluteStateOfCharge = 0x65, UsageRemainingCapacity = 0x66;
    private const int HidpStatusSuccess = 0x00110000;
    private const int ValueCapsSize = 72;
    private const int ReportInput = 0, ReportFeature = 2;

    // Magic Keyboard 2015, with numeric keypad, 2021 (with and without Touch ID, numeric keypad) and 2024 (USB-C).
    private static readonly HashSet<ushort> KeyboardProducts = [0x0267, 0x026C, 0x029A, 0x029C, 0x029F, 0x0320, 0x0321, 0x0322];

    internal static bool IsMagicKeyboard(ushort vendor, ushort product) =>
        vendor is AppleUsbVendor or AppleBluetoothVendor && KeyboardProducts.Contains(product);

    /// <summary>Converts a raw HID value to percent, or null if it makes no sense.</summary>
    internal static int? ToPercent(ushort page, ushort usage, uint raw, int logicalMin, int logicalMax)
    {
        // Absolute State Of Charge is defined in percent; Apple declares a logical maximum of 255 but sends 0-100.
        if (page == PageBatterySystem && usage is UsageAbsoluteStateOfCharge or UsageRemainingCapacity)
        {
            return raw <= 100 ? (int)raw : null;
        }

        long value = raw;
        if (logicalMax <= logicalMin || value < logicalMin || value > logicalMax)
        {
            return null;
        }

        return (int)Math.Round((value - logicalMin) * 100.0 / (logicalMax - logicalMin));
    }

    /// <summary>Returns 0-100, or null when no Magic Keyboard is connected or it does not report a level.</summary>
    public static int? Read()
    {
        try
        {
            foreach (string path in HidInterfaces())
            {
                if (ReadDevice(path) is int level)
                {
                    return level;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ExternalException)
        {
        }

        return null;
    }

    private static List<string> HidInterfaces()
    {
        HidD_GetHidGuid(out Guid guid);
        if (CM_Get_Device_Interface_List_SizeW(out uint size, ref guid, null, 0) != 0 || size <= 1)
        {
            return [];
        }

        var buffer = new char[size];
        if (CM_Get_Device_Interface_ListW(ref guid, null, buffer, size, 0) != 0)
        {
            return [];
        }

        return [.. new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries)];
    }

    private static SafeFileHandle Open(string path)
    {
        // Read/write access is needed to request reports; fall back to none, which still allows HidD_* queries.
        SafeFileHandle handle = Native.CreateFileW(path, 0xC0000000, 3, 0, 3, 0, 0);
        if (!handle.IsInvalid)
        {
            return handle;
        }

        handle.Dispose();
        return Native.CreateFileW(path, 0, 3, 0, 3, 0, 0);
    }

    private static unsafe int? ReadDevice(string path)
    {
        using SafeFileHandle handle = Open(path);
        if (handle.IsInvalid)
        {
            return null;
        }

        var attributes = new HiddAttributes { Size = (uint)sizeof(HiddAttributes) };
        if (!HidD_GetAttributes(handle, ref attributes) || !IsMagicKeyboard(attributes.VendorId, attributes.ProductId))
        {
            return null;
        }

        if (!HidD_GetPreparsedData(handle, out nint preparsed))
        {
            return null;
        }

        try
        {
            HidpCaps caps;
            if (HidP_GetCaps(preparsed, &caps) != HidpStatusSuccess)
            {
                return null;
            }

            return ReadValue(handle, preparsed, ReportInput, caps.NumberInputValueCaps, caps.InputReportByteLength)
                ?? ReadValue(handle, preparsed, ReportFeature, caps.NumberFeatureValueCaps, caps.FeatureReportByteLength);
        }
        finally
        {
            HidD_FreePreparsedData(preparsed);
        }
    }

    private static unsafe int? ReadValue(SafeFileHandle handle, nint preparsed, int type, ushort count, ushort reportLength)
    {
        if (count == 0 || reportLength == 0)
        {
            return null;
        }

        var caps = new byte[count * ValueCapsSize];
        ushort length = count;
        fixed (byte* p = caps)
        {
            if (HidP_GetValueCaps(type, p, ref length, preparsed) != HidpStatusSuccess)
            {
                return null;
            }
        }

        for (int i = 0; i < length; i++)
        {
            ReadOnlySpan<byte> cap = caps.AsSpan(i * ValueCapsSize, ValueCapsSize);
            ushort page = BinaryPrimitives.ReadUInt16LittleEndian(cap);
            byte reportId = cap[2];
            bool isRange = cap[12] != 0;
            ushort usage = BinaryPrimitives.ReadUInt16LittleEndian(cap[56..]);
            if (isRange || !IsBatteryUsage(page, usage))
            {
                continue;
            }

            int min = BinaryPrimitives.ReadInt32LittleEndian(cap[40..]);
            int max = BinaryPrimitives.ReadInt32LittleEndian(cap[44..]);
            ushort link = BinaryPrimitives.ReadUInt16LittleEndian(cap[6..]);

            var report = new byte[reportLength];
            report[0] = reportId;
            bool got = type == ReportInput
                ? HidD_GetInputReport(handle, report, reportLength)
                : HidD_GetFeature(handle, report, reportLength);
            if (!got)
            {
                continue;
            }

            fixed (byte* r = report)
            {
                if (HidP_GetUsageValue(type, page, link, usage, out uint raw, preparsed, r, reportLength) == HidpStatusSuccess
                    && ToPercent(page, usage, raw, min, max) is int percent)
                {
                    return percent;
                }
            }
        }

        return null;
    }

    private static bool IsBatteryUsage(ushort page, ushort usage) =>
        (page == PageBatterySystem && usage is UsageAbsoluteStateOfCharge or UsageRemainingCapacity)
        || (page == PageGenericDeviceControls && usage == UsageBatteryStrength);

    [StructLayout(LayoutKind.Sequential)]
    private struct HiddAttributes
    {
        public uint Size;
        public ushort VendorId, ProductId, VersionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct HidpCaps
    {
        public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        public fixed ushort Reserved[17];
        public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
            NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
            NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
    }

    [LibraryImport("hid.dll")]
    private static partial void HidD_GetHidGuid(out Guid guid);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_GetAttributes(SafeFileHandle device, ref HiddAttributes attributes);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_GetPreparsedData(SafeFileHandle device, out nint preparsed);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_FreePreparsedData(nint preparsed);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_GetInputReport(SafeFileHandle device, [In, Out] byte[] report, uint length);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_GetFeature(SafeFileHandle device, [In, Out] byte[] report, uint length);

    [LibraryImport("hid.dll")]
    private static unsafe partial int HidP_GetCaps(nint preparsed, HidpCaps* caps);

    [LibraryImport("hid.dll")]
    private static unsafe partial int HidP_GetValueCaps(int reportType, byte* valueCaps, ref ushort length, nint preparsed);

    [LibraryImport("hid.dll")]
    private static unsafe partial int HidP_GetUsageValue(
        int reportType, ushort usagePage, ushort linkCollection, ushort usage, out uint value, nint preparsed, byte* report, uint length);

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_Interface_List_SizeW(out uint length, ref Guid interfaceClass, string? deviceId, uint flags);

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_Interface_ListW(ref Guid interfaceClass, string? deviceId, [Out] char[] buffer, uint length, uint flags);
}
