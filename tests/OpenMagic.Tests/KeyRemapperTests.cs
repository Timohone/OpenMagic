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
    public void Ctrl_is_left_alone_so_the_start_menu_never_opens()
    {
        var (map, output) = Create();
        Assert.False(map.Process(Key(KeyRemapper.VkLControl, true), output));
        Assert.Empty(output);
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
    public void Option_G_types_at_sign_on_swiss_layer()
    {
        var map = new KeyRemapper(new Settings { OptionLayer = OptionLayer.GermanSwitzerland, Layout = PhysicalLayout.Ansi });
        map.Process(Key(KeyRemapper.VkLMenu, true), []);
        var output = new List<KeyEvent>();
        Assert.True(map.Process(Key(0x47, true, scan: 0x22), output));
        Assert.Contains(output, e => e.Unicode == '@' && e.Down);
        Assert.Equal(new KeyEvent(KeyRemapper.VkLMenu, true), output[^1]);
    }

    [Fact]
    public void F3_opens_task_view()
    {
        var map = new KeyRemapper(new Settings { Layout = PhysicalLayout.Ansi });
        var output = new List<KeyEvent>();
        Assert.True(map.Process(Key(0x72, true), output));
        Assert.Equal(new KeyEvent(KeyRemapper.VkLWin, true), output[0]);
        Assert.Equal(new KeyEvent(KeyRemapper.VkTab, true), output[1]);
    }

    [Fact]
    public void F2_raises_brightness()
    {
        int received = 0;
        var map = new KeyRemapper(new Settings { Layout = PhysicalLayout.Ansi }) { OnBrightness = d => received = d };
        Assert.True(map.Process(Key(0x71, true), []));
        Assert.Equal(1, received);
    }

    [Fact]
    public void F12_becomes_volume_up()
    {
        var map = new KeyRemapper(new Settings { Layout = PhysicalLayout.Ansi });
        var output = new List<KeyEvent>();
        Assert.True(map.Process(Key(0x7B, true), output));
        Assert.Equal(new KeyEvent(0xAF, true), Assert.Single(output));
    }

    [Fact]
    public void Option_2_types_at_sign_on_spanish_layer()
    {
        var map = new KeyRemapper(new Settings { OptionLayer = OptionLayer.Spanish, Layout = PhysicalLayout.Ansi });
        map.Process(Key(KeyRemapper.VkLMenu, true), []);
        var output = new List<KeyEvent>();
        Assert.True(map.Process(Key(0x32, true, scan: 0x03), output));
        Assert.Contains(output, e => e.Unicode == '@' && e.Down);
    }

    [Fact]
    public void Option_Shift_7_types_backslash()
    {
        var map = new KeyRemapper(new Settings { OptionLayer = OptionLayer.German, Layout = PhysicalLayout.Ansi });
        map.Process(Key(KeyRemapper.VkLMenu, true), []);
        map.Process(Key(KeyRemapper.VkLShift, true), []);
        var output = new List<KeyEvent>();
        Assert.True(map.Process(Key(0x37, true, scan: 0x08), output));
        Assert.Contains(output, e => e.Unicode == '\\');
    }

    [Fact]
    public void Key_repeat_of_Cmd_does_not_leave_it_stuck()
    {
        var (map, _) = Create();
        map.Process(Key(KeyRemapper.VkLWin, true), []);
        map.Process(Key(KeyRemapper.VkLWin, true), []);
        map.Process(Key(KeyRemapper.VkLWin, true), []);
        map.Process(Key(KeyRemapper.VkLWin, false), []);
        var output = new List<KeyEvent>();
        Assert.False(map.Process(Key(KeyRemapper.VkLeft, true), output));
    }

    [Fact]
    public void Battery_alert_fires_once_and_rearms_after_charging()
    {
        var alert = new BatteryAlert();
        Assert.False(alert.ShouldAlert(50, 20));
        Assert.True(alert.ShouldAlert(19, 20));
        Assert.False(alert.ShouldAlert(18, 20));
        Assert.False(alert.ShouldAlert(23, 20));
        Assert.False(alert.ShouldAlert(60, 20));
        Assert.True(alert.ShouldAlert(15, 20));
        Assert.False(alert.ShouldAlert(null, 20));
        Assert.False(new BatteryAlert().ShouldAlert(5, 0));
    }

    [Fact]
    public void Battery_values_above_100_are_rejected()
    {
        Assert.Equal(80, BatteryReader.Normalize(80));
        Assert.Null(BatteryReader.Normalize(255));
    }

    [Fact]
    public void Invalid_settings_are_sanitized()
    {
        var s = new Settings { Style = (ModifierStyle)99, Layout = (PhysicalLayout)99 }.Sanitized();
        Assert.Equal(ModifierStyle.Mac, s.Style);
        Assert.Equal(PhysicalLayout.Iso, s.Layout);
    }
}
