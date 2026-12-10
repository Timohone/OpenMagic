using Xunit;

namespace OpenMagic.Tests;

public class KeyRemapperTests
{
    private static (KeyRemapper Map, List<KeyEvent> Out) Create(ModifierStyle style = ModifierStyle.Mac, PhysicalLayout layout = PhysicalLayout.Ansi)
        => (new KeyRemapper(new Settings { Style = style, Layout = layout }), []);

    private static KeyInput Key(ushort vk, bool down, ushort scan = 0, bool ext = false) => new(vk, scan, ext, down);

    [Fact]
    public void Cmd_becomes_Ctrl()
    {
        var (map, output) = Create();
        Assert.True(map.Process(Key(KeyRemapper.VkLWin, true), output));
        Assert.Equal(new KeyEvent(KeyRemapper.VkLControl, true), Assert.Single(output));
    }

    [Fact]
    public void Disabled_passes_everything_through()
    {
        var map = new KeyRemapper(new Settings { Enabled = false });
        var output = new List<KeyEvent>();
        Assert.False(map.Process(Key(KeyRemapper.VkLWin, true), output));
        Assert.Empty(output);
    }

    [Fact]
    public void Windows_order_swaps_win_and_alt()
    {
        var (map, output) = Create(ModifierStyle.WindowsOrder);
        Assert.True(map.Process(Key(KeyRemapper.VkLMenu, true), output));
        Assert.Equal(KeyRemapper.VkLWin, output[0].Vk);
    }

    [Fact]
    public void Iso_swaps_grave_and_non_us_backslash()
    {
        var (map, output) = Create(ModifierStyle.Off, PhysicalLayout.Iso);
        Assert.True(map.Process(Key(0xC0, true, scan: 0x29), output));
        Assert.Equal((ushort)0x56, Assert.Single(output).Scan);
    }

    [Fact]
    public void Cmd_Left_sends_Home_without_Ctrl()
    {
        var (map, output) = Create();
        map.Process(Key(KeyRemapper.VkLWin, true), []);
        Assert.True(map.Process(Key(KeyRemapper.VkLeft, true), output));
        Assert.Contains(new KeyEvent(KeyRemapper.VkHome, true, true), output);
        Assert.Equal(new KeyEvent(KeyRemapper.VkLControl, false), output[0]);
    }

    [Fact]
    public void Swallowed_key_release_is_swallowed_too()
    {
        var (map, _) = Create();
        map.Process(Key(KeyRemapper.VkLWin, true), []);
        map.Process(Key(KeyRemapper.VkLeft, true), []);
        Assert.True(map.Process(Key(KeyRemapper.VkLeft, false), []));
    }

    [Fact]
    public void Invalid_settings_are_sanitized()
    {
        var s = new Settings { Style = (ModifierStyle)99, Layout = (PhysicalLayout)99 }.Sanitized();
        Assert.Equal(ModifierStyle.Mac, s.Style);
        Assert.Equal(PhysicalLayout.Iso, s.Layout);
    }
}
