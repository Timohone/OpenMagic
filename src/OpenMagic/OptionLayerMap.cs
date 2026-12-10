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
}
