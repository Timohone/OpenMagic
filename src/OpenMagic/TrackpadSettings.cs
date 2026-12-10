using Microsoft.Win32;

namespace OpenMagic;

/// <summary>Reads and writes the standard Windows Precision Touchpad options for the current user.</summary>
internal static class TrackpadSettings
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad";

    public static readonly (string Name, string Label)[] Toggles =
    [
        ("TapsEnabled", "Tap to click"),
        ("TwoFingerTapEnabled", "Two-finger tap = right click"),
        ("TapAndDrag", "Tap and drag"),
        ("ZoomEnabled", "Pinch to zoom"),
        ("PanEnabled", "Two-finger scroll"),
        ("RightClickZoneEnabled", "Right-click in bottom-right corner"),
    ];

    private const string ScrollDirection = "ScrollDirection";

    public static bool Get(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return key?.GetValue(name) is int value && value != 0;
    }

    public static void Set(string name, bool enabled)
    {
        if (!Array.Exists(Toggles, t => t.Name == name))
        {
            throw new ArgumentException("Unknown setting.", nameof(name));
        }

        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue(name, enabled ? 1 : 0, RegistryValueKind.DWord);
    }

    /// <summary>Natural scrolling: content follows the fingers (value 0).</summary>
    public static bool GetNaturalScrolling()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return key?.GetValue(ScrollDirection) is int value && value == 0;
    }

    public static void SetNaturalScrolling(bool natural)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue(ScrollDirection, natural ? 0 : -1, RegistryValueKind.DWord);
    }
}
