namespace OpenMagic;

/// <summary>Maps the physical keys to the characters a Mac produces with the Option key.</summary>
internal static class OptionLayerMap
{
    private const ushort Key3 = 0x04, Key5 = 0x06, Key6 = 0x07, Key7 = 0x08, Key8 = 0x09, Key9 = 0x0A,
        KeyE = 0x12, KeyG = 0x22, KeyL = 0x26, KeyN = 0x31;

    private static readonly Dictionary<(ushort Scan, bool Shift), char> Common = new()
    {
        [(Key5, false)] = '[',
        [(Key6, false)] = ']',
        [(Key7, false)] = '|',
        [(Key7, true)] = '\\',
        [(Key8, false)] = '{',
        [(Key9, false)] = '}',
        [(KeyN, false)] = '~',
        [(KeyE, false)] = '€',
    };

    public static bool TryGet(OptionLayer layer, ushort scan, bool shift, out char value)
    {
        value = '\0';
        if (layer == OptionLayer.Off)
        {
            return false;
        }

        if (layer is OptionLayer.French or OptionLayer.Spanish or OptionLayer.Italian)
        {
            return TryGetRomance(layer, scan, shift, out value);
        }

        if (Common.TryGetValue((scan, shift), out value))
        {
            return true;
        }

        if (shift)
        {
            return false;
        }

        value = (layer, scan) switch
        {
            (OptionLayer.GermanSwitzerland, KeyG) => '@',
            (OptionLayer.GermanSwitzerland, Key3) => '#',
            (OptionLayer.German, KeyL) => '@',
            _ => '\0',
        };
        return value != '\0';
    }

    private static bool TryGetRomance(OptionLayer layer, ushort scan, bool shift, out char value)
    {
        value = (layer, scan, shift) switch
        {
            (OptionLayer.French, 0x06, false) => '{',
            (OptionLayer.French, 0x06, true) => '[',
            (OptionLayer.French, 0x0C, false) => '}',
            (OptionLayer.French, 0x0C, true) => ']',
            (OptionLayer.French, KeyL, true) => '|',
            (OptionLayer.Spanish, 0x03, false) => '@',
            (OptionLayer.Spanish, Key3, false) => '#',
            (OptionLayer.Spanish, 0x02, false) => '|',
            (OptionLayer.Spanish, 0x29, false) => '\\',
            (OptionLayer.Spanish, 0x1A, false) => '[',
            (OptionLayer.Spanish, 0x1B, false) => ']',
            (OptionLayer.Spanish, 0x1A, true) => '{',
            (OptionLayer.Spanish, 0x1B, true) => '}',
            (OptionLayer.Italian, 0x27, false) => '@',
            (OptionLayer.Italian, 0x28, false) => '#',
            (OptionLayer.Italian, 0x1A, false) => '[',
            (OptionLayer.Italian, 0x1B, false) => ']',
            (OptionLayer.Italian, 0x1A, true) => '{',
            (OptionLayer.Italian, 0x1B, true) => '}',
            (_, KeyE, false) => '€',
            _ => '\0',
        };
        return value != '\0';
    }
}
