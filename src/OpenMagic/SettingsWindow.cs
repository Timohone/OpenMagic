using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace OpenMagic;

/// <summary>Settings window in the style of the Windows 11 Settings app (Fluent theme, cards, toggle switches).</summary>
internal sealed class SettingsWindow : Window
{
    private const string ToggleStyleXaml = """
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
               xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ToggleButton">
          <Setter Property="Cursor" Value="Hand"/>
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="ToggleButton">
                <Grid Width="44" Height="22" Background="Transparent">
                  <Border x:Name="Track" CornerRadius="11" BorderThickness="1" BorderBrush="#99808080" Background="Transparent"/>
                  <Ellipse x:Name="Knob" Width="12" Height="12" Fill="#99808080" HorizontalAlignment="Left" Margin="5,0,0,0"/>
                </Grid>
                <ControlTemplate.Triggers>
                  <Trigger Property="IsChecked" Value="True">
                    <Setter TargetName="Track" Property="Background" Value="{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}"/>
                    <Setter TargetName="Track" Property="BorderBrush" Value="{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}"/>
                    <Setter TargetName="Knob" Property="Fill" Value="White"/>
                    <Setter TargetName="Knob" Property="HorizontalAlignment" Value="Right"/>
                    <Setter TargetName="Knob" Property="Margin" Value="0,0,5,0"/>
                  </Trigger>
                  <Trigger Property="IsMouseOver" Value="True">
                    <Setter TargetName="Knob" Property="Width" Value="14"/>
                    <Setter TargetName="Knob" Property="Height" Value="14"/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
        """;

    private readonly Settings _settings;
    private readonly bool _dark = IsDarkMode();
    private readonly Style _toggleStyle = (Style)XamlReader.Parse(ToggleStyleXaml);
    private readonly Brush _accent;
    private readonly Brush _cardFill, _cardStroke, _divider, _muted;

    public SettingsWindow(Settings settings)
    {
        _settings = settings;
        _accent = Frozen(_dark ? Color.FromRgb(0x60, 0xCD, 0xFF) : Color.FromRgb(0x00, 0x67, 0xC0));
        _cardFill = Frozen(_dark ? Color.FromArgb(0x0D, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0xB3, 0xFF, 0xFF, 0xFF));
        _cardStroke = Frozen(_dark ? Color.FromArgb(0x19, 0x00, 0x00, 0x00) : Color.FromArgb(0x0F, 0x00, 0x00, 0x00));
        _divider = Frozen(_dark ? Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x0F, 0x00, 0x00, 0x00));
        _muted = Frozen(_dark ? Color.FromRgb(0xC5, 0xC5, 0xC5) : Color.FromRgb(0x5F, 0x5F, 0x5F));

        ThemeMode = ThemeMode.System;
        Title = "OpenMagic";
        Width = 640;
        Height = 780;
        MinWidth = 480;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        using (var icon = AppIcon.Create(64))
        {
            Icon = AppIcon.ToImageSource(icon);
        }

        var stack = new StackPanel { Margin = new Thickness(32, 24, 32, 32) };
        stack.Children.Add(new TextBlock { Text = "OpenMagic", FontSize = 28, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock { Text = "Magic Keyboard and Magic Trackpad for Windows", Foreground = _muted, Margin = new Thickness(0, 2, 0, 8) });

        stack.Children.Add(Heading("Keyboard"));
        stack.Children.Add(Card(
            Row("Remapping", "Turn all keyboard changes on or off", Toggle(_settings.Enabled, on => _settings.Enabled = on, save: true)),
            Row("Modifier keys", "How Cmd and Option behave", Combo(_settings.Style, v => _settings.Style = v,
                ("Mac style (Cmd = Ctrl)", ModifierStyle.Mac),
                ("Windows order (swap Cmd and Option)", ModifierStyle.WindowsOrder),
                ("Off", ModifierStyle.Off))),
            Row("Physical keyboard", "Fixes the swapped keys next to Shift and 1", Combo(_settings.Layout, v => _settings.Layout = v,
                ("ISO (DE, CH, FR, UK, ...)", PhysicalLayout.Iso),
                ("ANSI (US)", PhysicalLayout.Ansi),
                ("JIS (Japanese)", PhysicalLayout.Jis))),
            Row("Media keys on F7–F12", "Previous, play/pause, next, mute, volume down and up", Toggle(_settings.MediaKeys, on => _settings.MediaKeys = on, save: true)),
            Row("Brightness keys on F1/F2", "Change monitor brightness (needs DDC/CI support)", Toggle(_settings.BrightnessKeys, on => _settings.BrightnessKeys = on, save: true)),
            Row("Mac functions on F3–F6", "Task view, search, voice typing, notifications", Toggle(_settings.MacFunctionKeys, on => _settings.MacFunctionKeys = on, save: true)),
            Row("Option key characters", "Type @ [ ] { } | \\ ~ with Option like on a Mac", Combo(_settings.OptionLayer, v => _settings.OptionLayer = v,
                ("Off", OptionLayer.Off),
                ("German (Switzerland)", OptionLayer.GermanSwitzerland),
                ("German (Germany)", OptionLayer.German),
                ("French", OptionLayer.French),
                ("Spanish", OptionLayer.Spanish),
                ("Italian", OptionLayer.Italian)))));

        var trackpadRows = new List<FrameworkElement>
        {
            Row("Natural scrolling", "Content follows your fingers", Toggle(TrackpadSettings.GetNaturalScrolling(), TrackpadSettings.SetNaturalScrolling, save: false)),
        };
        foreach (var (name, label) in TrackpadSettings.Toggles)
        {
            string key = name;
            trackpadRows.Add(Row(label, null, Toggle(TrackpadSettings.Get(key), on => TrackpadSettings.Set(key, on), save: false)));
        }

        if (TrackpadClick.IsDriverInstalled)
        {
            trackpadRows.Add(Row("Click feel", "Silent is much quieter. Off: the pad no longer clicks, use tap to click. Asks for admin rights", ClickCombo(TrackpadClick.Read())));
        }

        stack.Children.Add(Heading("Trackpad"));
        stack.Children.Add(Card([.. trackpadRows]));

        var batteryText = new TextBlock { FontSize = 14, FontWeight = FontWeights.SemiBold, Text = BatteryLabel(BatteryReader.ReadTrackpad()) };
        var keyboardBatteryText = new TextBlock { FontSize = 14, FontWeight = FontWeights.SemiBold, Text = BatteryLabel(KeyboardBattery.Read()) };
        stack.Children.Add(Heading("Battery"));
        stack.Children.Add(Card(
            Row("Trackpad battery", "Read from the trackpad driver (USB and Bluetooth)", batteryText),
            Row("Keyboard battery", "Bluetooth only: over USB Windows cannot read the keyboard battery", keyboardBatteryText),
            Row("Low battery alert", "Show a notification when the trackpad or keyboard runs low", Combo(_settings.BatteryAlertPercent, v => _settings.BatteryAlertPercent = v,
                ("Off", 0), ("At 10 %", 10), ("At 20 %", 20), ("At 30 %", 30)))));

        stack.Children.Add(Heading("General"));
        stack.Children.Add(Card(
            Row("Start with Windows", "Run quietly in the notification area at sign-in", Toggle(Autostart.IsEnabled(), Autostart.Set, save: false))));

        stack.Children.Add(new TextBlock
        {
            Text = "Free and open source (MIT). github.com/Timohone/OpenMagic",
            Foreground = _muted,
            FontSize = 12,
            Margin = new Thickness(4, 20, 0, 0),
        });

        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack };
    }

    internal static string BatteryLabel(int? level) => level is int v ? $"{v} %" : "Not available";

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static TextBlock Heading(string text) => new()
    {
        Text = text,
        FontSize = 14,
        FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(2, 20, 0, 8),
    };

    private Border Card(params FrameworkElement[] rows)
    {
        var panel = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            if (i > 0)
            {
                panel.Children.Add(new Border { Height = 1, Background = _divider });
            }

            panel.Children.Add(rows[i]);
        }

        return new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = _cardStroke,
            Background = _cardFill,
            Child = panel,
        };
    }

    private Grid Row(string title, string? description, FrameworkElement control)
    {
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = title, FontSize = 14 });
        if (description is not null)
        {
            text.Children.Add(new TextBlock { Text = description, FontSize = 12, Foreground = _muted, TextWrapping = TextWrapping.Wrap });
        }

        control.VerticalAlignment = VerticalAlignment.Center;
        control.Margin = new Thickness(16, 0, 0, 0);

        var grid = new Grid { MinHeight = 60, Margin = new Thickness(16, 10, 16, 10) };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(text);
        Grid.SetColumn(control, 1);
        grid.Children.Add(control);
        return grid;
    }

    private ToggleButton Toggle(bool value, Action<bool> apply, bool save)
    {
        var toggle = new ToggleButton { Style = _toggleStyle, Tag = _accent, IsChecked = value };
        toggle.Click += (_, _) =>
        {
            apply(toggle.IsChecked == true);
            if (save)
            {
                SettingsStore.Save(_settings);
            }
        };
        return toggle;
    }

    private static readonly (string Text, ClickFeel Value)[] ClickOptions =
    [
        ("Silent", ClickFeel.Silent),
        ("Light", ClickFeel.Light),
        ("Medium", ClickFeel.Medium),
        ("Firm (loud)", ClickFeel.Firm),
        ("Off (tap to click only)", ClickFeel.Off),
    ];

    private static ComboBox ClickCombo(ClickFeel? current)
    {
        var combo = new ComboBox { MinWidth = 230 };
        foreach (var (text, _) in ClickOptions)
        {
            combo.Items.Add(text);
        }

        int Index(ClickFeel? feel) => Array.FindIndex(ClickOptions, o => o.Value == feel);
        int applied = Index(current);
        combo.SelectedIndex = applied;
        bool busy = false;
        combo.SelectionChanged += async (_, _) =>
        {
            if (busy || combo.SelectedIndex < 0 || combo.SelectedIndex == applied)
            {
                return;
            }

            busy = true;
            combo.IsEnabled = false;
            bool ok = await TrackpadClick.ChangeAsync(ClickOptions[combo.SelectedIndex].Value);
            applied = ok ? combo.SelectedIndex : applied;
            combo.SelectedIndex = applied;
            combo.IsEnabled = true;
            busy = false;
            if (ok)
            {
                MessageBox.Show(
                    "The new click feel is saved. If the trackpad feels wrong or no longer clicks, unplug it, switch it off and on again, and reconnect it.",
                    "OpenMagic", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(
                    "The click feel was not changed. The admin request was cancelled, is still waiting for approval, or did not reach the trackpad driver.",
                    "OpenMagic", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        return combo;
    }

    private ComboBox Combo<T>(T current, Action<T> apply, params (string Text, T Value)[] options)
        where T : struct
    {
        var combo = new ComboBox { MinWidth = 230 };
        foreach (var (text, _) in options)
        {
            combo.Items.Add(text);
        }

        combo.SelectedIndex = Array.FindIndex(options, o => EqualityComparer<T>.Default.Equals(o.Value, current));
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex >= 0)
            {
                apply(options[combo.SelectedIndex].Value);
                SettingsStore.Save(_settings);
            }
        };
        return combo;
    }

    private static bool IsDarkMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
    }
}
