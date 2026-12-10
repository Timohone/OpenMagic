using System.Runtime.InteropServices;

namespace OpenMagic;

internal sealed class KeyboardHook : IDisposable
{
    private readonly KeyRemapper _remapper;
    private readonly Native.HookProc _proc;
    private readonly List<KeyEvent> _buffer = [];
    private nint _hook;

    public KeyboardHook(KeyRemapper remapper)
    {
        _remapper = remapper;
        _proc = Callback;
        _hook = Native.SetWindowsHookExW(Native.WhKeyboardLl, _proc, Native.GetModuleHandleW(null), 0);
        if (_hook == 0)
        {
            throw new InvalidOperationException("Keyboard hook could not be installed.");
        }
    }

    private nint Callback(int code, nint wParam, nint lParam)
    {
        if (code < 0)
        {
            return Native.CallNextHookEx(_hook, code, wParam, lParam);
        }

        var data = Marshal.PtrToStructure<Native.KbdLlHookStruct>(lParam);
        bool ours = data.ExtraInfo == Native.InjectionMarker;
        bool injected = (data.Flags & Native.LlkhfInjected) != 0;
        if (ours || injected)
        {
            return Native.CallNextHookEx(_hook, code, wParam, lParam);
        }

        int msg = (int)wParam;
        bool down = msg is Native.WmKeyDown or Native.WmSysKeyDown;
        bool extended = (data.Flags & Native.LlkhfExtended) != 0;

        _buffer.Clear();
        var input = new KeyInput((ushort)data.VkCode, (ushort)data.ScanCode, extended, down);
        bool swallow;
        try
        {
            swallow = _remapper.Process(input, _buffer);
        }
        catch (Exception)
        {
            // Never block typing because of a bug: pass the key through unchanged.
            return Native.CallNextHookEx(_hook, code, wParam, lParam);
        }

        if (!swallow)
        {
            return Native.CallNextHookEx(_hook, code, wParam, lParam);
        }

        Inject(_buffer);
        return 1;
    }

    private static void Inject(List<KeyEvent> events)
    {
        if (events.Count == 0)
        {
            return;
        }

        var inputs = new Native.Input[events.Count];
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e.Unicode != 0)
            {
                inputs[i] = new Native.Input
                {
                    Type = 1,
                    Ki = new Native.KeybdInput { Vk = 0, Scan = e.Unicode, Flags = Native.KeyeventfUnicode | (e.Down ? 0u : Native.KeyeventfKeyUp), ExtraInfo = Native.InjectionMarker },
                };
                continue;
            }

            uint flags = e.Down ? 0u : Native.KeyeventfKeyUp;
            if (e.Extended)
            {
                flags |= Native.KeyeventfExtendedKey;
            }

            if (e.Scan != 0)
            {
                flags |= Native.KeyeventfScancode;
            }

            inputs[i] = new Native.Input
            {
                Type = 1,
                Ki = new Native.KeybdInput { Vk = e.Vk, Scan = e.Scan, Flags = flags, ExtraInfo = Native.InjectionMarker },
            };
        }

        _ = Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.Input>());
    }

    public void Dispose()
    {
        if (_hook != 0)
        {
            _ = Native.UnhookWindowsHookEx(_hook);
            _hook = 0;
        }
    }
}
