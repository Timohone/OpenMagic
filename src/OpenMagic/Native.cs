using System.Runtime.InteropServices;

namespace OpenMagic;

internal static partial class Native
{
    public const int WhKeyboardLl = 13;
    public const int WmKeyDown = 0x0100, WmKeyUp = 0x0101, WmSysKeyDown = 0x0104, WmSysKeyUp = 0x0105;
    public const uint KeyeventfExtendedKey = 0x1, KeyeventfKeyUp = 0x2, KeyeventfUnicode = 0x4, KeyeventfScancode = 0x8;
    public const uint LlkhfExtended = 0x01, LlkhfInjected = 0x10;

    /// <summary>Marker placed in dwExtraInfo so our own injected keys are never processed twice.</summary>
    public static readonly nuint InjectionMarker = 0x4F4D4147;

    public delegate nint HookProc(int nCode, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct KbdLlHookStruct
    {
        public uint VkCode, ScanCode, Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Input
    {
        public uint Type;
        public KeybdInput Ki;
        public long Padding;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KeybdInput
    {
        public ushort Vk, Scan;
        public uint Flags, Time;
        public nuint ExtraInfo;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial nint SetWindowsHookExW(int idHook, HookProc lpfn, nint hMod, uint dwThreadId);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnhookWindowsHookEx(nint hhk);

    [LibraryImport("user32.dll")]
    public static partial nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial uint SendInput(uint nInputs, [In] Input[] pInputs, int cbSize);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint GetModuleHandleW(string? lpModuleName);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(
        string fileName, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeviceIoControl(
        Microsoft.Win32.SafeHandles.SafeFileHandle device, uint code, nint inBuffer, uint inSize,
        ref uint outBuffer, uint outSize, out uint bytesReturned, nint overlapped);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool LockWorkStation();

    [LibraryImport("user32.dll")]
    public static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    public static partial int GetWindowLong(nint hwnd, int index);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ShowWindowAsync(nint hwnd, int command);

    /// <summary>Minimizes the active window if it can be minimized (never the taskbar or desktop).</summary>
    public static void MinimizeForeground()
    {
        const int GwlStyle = -16, WsMinimizeBox = 0x00020000, SwMinimize = 6;
        nint hwnd = GetForegroundWindow();
        if (hwnd != 0 && (GetWindowLong(hwnd, GwlStyle) & WsMinimizeBox) != 0)
        {
            ShowWindowAsync(hwnd, SwMinimize);
        }
    }
}
