using Xunit;

namespace OpenMagic.Tests;

public class TrackpadClickTests
{
    [Theory]
    [InlineData(ClickFeel.Silent)]
    [InlineData(ClickFeel.Light)]
    [InlineData(ClickFeel.Medium)]
    [InlineData(ClickFeel.Firm)]
    [InlineData(ClickFeel.Off)]
    public void Presets_round_trip_through_driver_values(ClickFeel feel)
    {
        var (disabled, click, release) = TrackpadClick.Values(feel);
        Assert.Equal(feel, TrackpadClick.FromValues(disabled, click, release));
    }

    [Fact]
    public void Click_requests_expire()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(TrackpadClick.IsFresh(now.AddSeconds(-30), now));
        Assert.False(TrackpadClick.IsFresh(now.AddMinutes(-6), now));
        Assert.False(TrackpadClick.IsFresh(now.AddMinutes(1), now));
    }
    [Fact]
    public void Silent_keeps_only_the_low_byte()
    {
        var (_, click, release) = TrackpadClick.Values(ClickFeel.Silent);
        Assert.Equal(0, click & 0xFFFF00);
        Assert.Equal(0, release & 0xFFFF00);
    }

    [Fact]
    public void Firm_matches_the_driver_default()
    {
        Assert.Equal(ClickFeel.Firm, TrackpadClick.FromValues(0, 526366, 131608));
        Assert.Null(TrackpadClick.FromValues(0, 0xFFFFFF, 0xFFFFFF));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("7")]
    [InlineData("silent")]
    [InlineData("Silent;Firm")]
    [InlineData("Light,Silent")]
    public void Elevated_mode_rejects_anything_but_a_preset_name(string? argument)
    {
        Assert.Equal(2, TrackpadClick.ApplyElevated(argument));
    }
}
