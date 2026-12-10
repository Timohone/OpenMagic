namespace OpenMagic;

public enum ModifierStyle
{
    /// <summary>Cmd acts as Ctrl, Ctrl acts as Win, Option stays Alt, plus macOS-like shortcuts.</summary>
    Mac,
    /// <summary>Swaps Cmd and Option so the physical order matches a PC keyboard (Ctrl, Win, Alt).</summary>
    WindowsOrder,
    Off,
}

public enum PhysicalLayout
{
    /// <summary>US-style keyboard, no physical fixes needed.</summary>
    Ansi,
    /// <summary>European keyboard (DE, CH, FR, UK, ...); fixes the swapped §/` and &lt;&gt; keys.</summary>
    Iso,
    /// <summary>Japanese keyboard, no physical fixes needed.</summary>
    Jis,
}

public sealed class Settings
{
    public bool Enabled { get; set; } = true;
    public ModifierStyle Style { get; set; } = ModifierStyle.Mac;
    public PhysicalLayout Layout { get; set; } = PhysicalLayout.Iso;

    /// <summary>Returns a copy with every value forced into a valid range.</summary>
    public Settings Sanitized() => new()
    {
        Enabled = Enabled,
        Style = Enum.IsDefined(Style) ? Style : ModifierStyle.Mac,
        Layout = Enum.IsDefined(Layout) ? Layout : PhysicalLayout.Iso,
    };
}
