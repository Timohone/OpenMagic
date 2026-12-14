namespace OpenMagic;

/// <summary>A single key transition to inject. <see cref="Scan"/> is used instead of <see cref="Vk"/> when non-zero.</summary>
internal readonly record struct KeyEvent(ushort Vk, bool Down, bool Extended = false, ushort Scan = 0, char Unicode = '\0');

internal readonly record struct KeyInput(ushort Vk, ushort Scan, bool Extended, bool Down);

/// <summary>
/// Pure remapping logic (no Windows calls) so it can be unit tested.
/// Only key codes are processed; nothing is stored or logged.
/// </summary>
internal sealed class KeyRemapper(Settings settings)
{
    public const ushort VkBack = 0x08, VkTab = 0x09, VkShift = 0x10,
        VkSpace = 0x20, VkEnd = 0x23, VkHome = 0x24, VkLeft = 0x25, VkUp = 0x26, VkRight = 0x27, VkDown = 0x28,
        VkEscape = 0x1B, VkSnapshot = 0x2C, VkDelete = 0x2E, Vk3 = 0x33, Vk4 = 0x34, Vk5 = 0x35,
        VkF = 0x46, VkH = 0x48, VkM = 0x4D, VkQ = 0x51, VkS = 0x53, VkLWin = 0x5B, VkRWin = 0x5C, VkF4 = 0x73, VkF11 = 0x7A, VkMask = 0xE8,
        VkLShift = 0xA0, VkRShift = 0xA1,
        VkLControl = 0xA2, VkRControl = 0xA3, VkLMenu = 0xA4, VkRMenu = 0xA5;

    private const ushort ScanGrave = 0x29, ScanNonUsBackslash = 0x56, ScanFakeCtrlFromAltGr = 0x21D;

    private readonly HashSet<ushort> _swallowed = [];
    private readonly HashSet<ushort> _cmdKeys = [];
    private bool _leftAltHeld;
    private bool _shiftHeld;
    private bool _ctrlHeld;
    private bool _switcherActive;

    private int _cmdHeld => _cmdKeys.Count;

    public Settings Settings { get; } = settings;

    public Action<int>? OnBrightness { get; set; }

    /// <summary>Cmd+M / Cmd+H: minimize the active window.</summary>
    public Action? OnMinimize { get; set; }

    /// <summary>Cmd+Ctrl+Q: lock the screen (Win+L cannot be injected).</summary>
    public Action? OnLock { get; set; }

    /// <summary>Processes one physical key event. Returns true if the original must be swallowed.</summary>
    public bool Process(KeyInput key, List<KeyEvent> output)
    {
        if (!Settings.Enabled)
        {
            return false;
        }

        if (!key.Down && _swallowed.Remove(key.Vk))
        {
            return true;
        }

        TrackModifiers(key);

        if (Settings.BrightnessKeys && !key.Extended && key.Vk is 0x70 or 0x71 && _cmdHeld == 0)
        {
            if (key.Down)
            {
                OnBrightness?.Invoke(key.Vk == 0x71 ? 1 : -1);
            }

            return true;
        }

        if (Settings.MacFunctionKeys && !key.Extended && key.Vk is >= 0x72 and <= 0x75 && _cmdHeld == 0)
        {
            if (key.Down)
            {
                // F3 Task view, F4 Search, F5 Voice typing, F6 Notifications
                ushort target = key.Vk switch { 0x72 => VkTab, 0x73 => VkS, 0x74 => 0x48, _ => 0x4E };
                output.Add(new KeyEvent(VkLWin, true));
                output.Add(new KeyEvent(target, true));
                output.Add(new KeyEvent(target, false));
                output.Add(new KeyEvent(VkLWin, false));
            }

            return true;
        }

        if (Settings.MediaKeys && !key.Extended && MediaKeyFor(key.Vk) is ushort media && _cmdHeld == 0)
        {
            output.Add(new KeyEvent(media, key.Down));
            return true;
        }

        if (key.Scan == ScanFakeCtrlFromAltGr)
        {
            return false;
        }

        if (FrenchAtKey(key, output))
        {
            return true;
        }

        if (OptionCharacter(key, output))
        {
            return true;
        }

        if (Settings.Layout == PhysicalLayout.Iso && SwapIsoKeys(key, output))
        {
            return true;
        }

        return Settings.Style switch
        {
            ModifierStyle.Mac => ProcessMac(key, output),
            ModifierStyle.WindowsOrder => ProcessWindowsOrder(key, output),
            _ => false,
        };
    }

    // The Magic Keyboard sends plain F7-F12 over USB; map them to the Mac media row.
    private static ushort? MediaKeyFor(ushort vk) => vk switch
    {
        0x76 => 0xB1,
        0x77 => 0xB3,
        0x78 => 0xB0,
        0x79 => 0xAD,
        0x7A => 0xAE,
        0x7B => 0xAF,
        _ => null,
    };

    // On a French Mac the key left of 1 types @ and Shift types #; Windows AZERTY puts ² there.
    private bool FrenchAtKey(KeyInput key, List<KeyEvent> output)
    {
        ushort topLeft = Settings.Layout == PhysicalLayout.Iso ? ScanNonUsBackslash : ScanGrave;
        if (Settings.OptionLayer != OptionLayer.French || key.Extended || key.Scan != topLeft || _leftAltHeld || _cmdHeld > 0)
        {
            return false;
        }

        if (key.Down)
        {
            char value = _shiftHeld ? '#' : '@';
            output.Add(new KeyEvent(0, true, Unicode: value));
            output.Add(new KeyEvent(0, false, Unicode: value));
        }

        return true;
    }

    private bool OptionCharacter(KeyInput key, List<KeyEvent> output)
    {
        if (!key.Down || key.Extended || !_leftAltHeld || _cmdHeld > 0 || Settings.Style == ModifierStyle.WindowsOrder)
        {
            return false;
        }

        if (!OptionLayerMap.TryGet(Settings.OptionLayer, key.Scan, _shiftHeld, out char value))
        {
            return false;
        }

        output.Add(new KeyEvent(VkLMenu, false));
        output.Add(new KeyEvent(0, true, Unicode: value));
        output.Add(new KeyEvent(0, false, Unicode: value));
        output.Add(new KeyEvent(VkLMenu, true));
        output.AddRange(Mask);
        _swallowed.Add(key.Vk);
        return true;
    }

    private void TrackModifiers(KeyInput key)
    {
        switch (key.Vk)
        {
            case VkLWin or VkRWin:
                if (key.Down)
                {
                    _cmdKeys.Add(key.Vk);
                }
                else
                {
                    _cmdKeys.Remove(key.Vk);
                }

                break;
            case VkLMenu:
                _leftAltHeld = key.Down;
                break;
            case VkLShift or VkRShift or VkShift:
                _shiftHeld = key.Down;
                break;
            case VkLControl or VkRControl when key.Scan != ScanFakeCtrlFromAltGr:
                _ctrlHeld = key.Down;
                break;
        }
    }

    private static bool SwapIsoKeys(KeyInput key, List<KeyEvent> output)
    {
        if (key.Extended)
        {
            return false;
        }

        ushort target = key.Scan switch
        {
            ScanGrave => ScanNonUsBackslash,
            ScanNonUsBackslash => ScanGrave,
            _ => 0,
        };

        if (target == 0)
        {
            return false;
        }

        output.Add(new KeyEvent(0, key.Down, false, target));
        return true;
    }

    private static bool ProcessWindowsOrder(KeyInput key, List<KeyEvent> output)
    {
        ushort target = key.Vk switch
        {
            VkLWin => VkLMenu,
            VkLMenu => VkLWin,
            VkRWin => VkRMenu,
            VkRMenu => VkRWin,
            _ => 0,
        };

        return Emit(output, target, key);
    }

    private bool ProcessMac(KeyInput key, List<KeyEvent> output)
    {
        switch (key.Vk)
        {
            case VkLWin:
                return EmitCmd(output, VkLControl, key);
            case VkRWin:
                return EmitCmd(output, VkRControl, key);
        }

        if (!key.Down)
        {
            return false;
        }

        if (_cmdHeld > 0)
        {
            return CmdShortcut(key, output);
        }

        if (_leftAltHeld)
        {
            return OptionShortcut(key, output);
        }

        return false;
    }

    private bool EmitCmd(List<KeyEvent> output, ushort ctrl, KeyInput key)
    {
        if (!key.Down && _cmdHeld == 0 && _switcherActive)
        {
            _switcherActive = false;
            output.Add(new KeyEvent(VkLMenu, false));
        }

        if (_switcherActive)
        {
            return true;
        }

        return Emit(output, ctrl, key);
    }

    private static bool Emit(List<KeyEvent> output, ushort target, KeyInput key)
    {
        if (target == 0)
        {
            return false;
        }

        output.Add(new KeyEvent(target, key.Down, IsExtendedVk(target)));
        return true;
    }

    private static bool IsExtendedVk(ushort vk) => vk is VkRControl or VkRMenu or VkLWin or VkRWin;

    private bool CmdShortcut(KeyInput key, List<KeyEvent> output)
    {
        KeyEvent[]? keys = (key.Vk, _shiftHeld, _ctrlHeld, _leftAltHeld) switch
        {
            // Screenshots: Cmd+Shift+3 whole screen (saved to Pictures\Screenshots), Cmd+Shift+4/5 area snip.
            (Vk3, true, _, false) => Isolated([new KeyEvent(VkLWin, true, true), .. Tap(VkSnapshot, true), new KeyEvent(VkLWin, false, true)]),
            (Vk4 or Vk5, true, _, false) => Isolated([
                new KeyEvent(VkLWin, true, true), new KeyEvent(VkLShift, true), .. Tap(VkS), new KeyEvent(VkLShift, false), new KeyEvent(VkLWin, false, true)]),
            (VkM or VkH, false, false, false) => Callback(OnMinimize),
            (VkQ, false, true, false) => Callback(OnLock),
            (VkF, false, true, false) => Isolated(Tap(VkF11)),
            (VkEscape, false, false, true) => Isolated([
                new KeyEvent(VkLControl, true), new KeyEvent(VkLShift, true), .. Tap(VkEscape), new KeyEvent(VkLShift, false), new KeyEvent(VkLControl, false)]),
            (VkBack, false, false, false) => Isolated([new KeyEvent(VkLShift, true), .. Tap(VkHome, true), new KeyEvent(VkLShift, false), .. Tap(VkBack)]),
            _ => CmdBasic(key.Vk),
        };

        if (keys is null)
        {
            return false;
        }

        output.AddRange(keys);
        _swallowed.Add(key.Vk);
        return true;
    }

    private static KeyEvent[] Callback(Action? action)
    {
        action?.Invoke();
        return [];
    }

    /// <summary>Releases every held modifier, sends the keys, then restores the modifiers.</summary>
    private KeyEvent[] Isolated(KeyEvent[] keys)
    {
        var list = new List<KeyEvent> { new(VkLControl, false) };
        if (_shiftHeld)
        {
            list.Add(new KeyEvent(VkLShift, false));
        }

        if (_leftAltHeld)
        {
            list.Add(new KeyEvent(VkLMenu, false));
        }

        list.AddRange(keys);
        if (_leftAltHeld)
        {
            list.Add(new KeyEvent(VkLMenu, true));
        }

        if (_shiftHeld)
        {
            list.Add(new KeyEvent(VkLShift, true));
        }

        list.Add(new KeyEvent(VkLControl, true));
        list.AddRange(Mask);
        return [.. list];
    }

    private KeyEvent[]? CmdBasic(ushort vk)
    {
        return vk switch
        {
            VkTab => TabSwitch(),
            VkQ => WithoutCtrl([new KeyEvent(VkLMenu, true), .. Tap(VkF4), new KeyEvent(VkLMenu, false)]),
            VkSpace => WithoutCtrl([new KeyEvent(VkLWin, true, true), .. Tap(VkS), new KeyEvent(VkLWin, false, true)]),
            VkLeft => WithoutCtrl(Tap(VkHome, true)),
            VkRight => WithoutCtrl(Tap(VkEnd, true)),
            VkUp => [.. Tap(VkHome, true)],
            VkDown => [.. Tap(VkEnd, true)],
            _ => null,
        };
    }

    private KeyEvent[] TabSwitch()
    {
        if (_switcherActive)
        {
            return [.. Tap(VkTab)];
        }

        _switcherActive = true;
        return [new KeyEvent(VkLControl, false), new KeyEvent(VkLMenu, true), .. Tap(VkTab)];
    }

    private bool OptionShortcut(KeyInput key, List<KeyEvent> output)
    {
        if (key.Vk is not (VkLeft or VkRight or VkBack or VkDelete))
        {
            return false;
        }

        bool ext = key.Vk is VkLeft or VkRight or VkDelete;
        output.Add(new KeyEvent(VkLMenu, false));
        output.Add(new KeyEvent(VkLControl, true));
        output.AddRange(Tap(key.Vk, ext));
        output.Add(new KeyEvent(VkLControl, false));
        output.Add(new KeyEvent(VkLMenu, true));
        output.AddRange(Mask);
        _swallowed.Add(key.Vk);
        return true;
    }

    /// <summary>
    /// An unassigned key tapped after modifiers are pressed again, so Windows never sees a bare
    /// Ctrl+Shift or Alt+Shift chord on release (those switch the keyboard layout or input language).
    /// </summary>
    internal static readonly KeyEvent[] Mask = [new(VkMask, true), new(VkMask, false)];

    private static KeyEvent[] WithoutCtrl(KeyEvent[] keys) =>
        [new KeyEvent(VkLControl, false), .. keys, new KeyEvent(VkLControl, true), .. Mask];

    private static KeyEvent[] Tap(ushort vk, bool extended = false) =>
        [new KeyEvent(vk, true, extended), new KeyEvent(vk, false, extended)];
}
