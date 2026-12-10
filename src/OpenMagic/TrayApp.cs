using System.Diagnostics;

namespace OpenMagic;

internal sealed class TrayApp : ApplicationContext
{
    private readonly Settings _settings = SettingsStore.Load();
    private readonly KeyboardHook _hook;
    private readonly NotifyIcon _tray;

    public TrayApp()
    {
        _hook = new KeyboardHook(new KeyRemapper(_settings));
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "OpenMagic",
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip(),
        };
        _tray.ContextMenuStrip.Opening += (_, _) => BuildMenu(_tray.ContextMenuStrip);
    }

    private void BuildMenu(ContextMenuStrip menu)
    {
        menu.Items.Clear();

        menu.Items.Add(Check("Keyboard remapping enabled", _settings.Enabled, on => _settings.Enabled = on));

        var style = new ToolStripMenuItem("Modifier keys");
        style.DropDownItems.Add(Radio("Mac style (Cmd = Ctrl, Ctrl = Win)", _settings.Style == ModifierStyle.Mac, () => _settings.Style = ModifierStyle.Mac));
        style.DropDownItems.Add(Radio("Windows order (swap Cmd / Option)", _settings.Style == ModifierStyle.WindowsOrder, () => _settings.Style = ModifierStyle.WindowsOrder));
        style.DropDownItems.Add(Radio("Off", _settings.Style == ModifierStyle.Off, () => _settings.Style = ModifierStyle.Off));
        menu.Items.Add(style);

        var layout = new ToolStripMenuItem("Physical keyboard");
        layout.DropDownItems.Add(Radio("ISO (DE, CH, FR, UK, ...)", _settings.Layout == PhysicalLayout.Iso, () => _settings.Layout = PhysicalLayout.Iso));
        layout.DropDownItems.Add(Radio("ANSI (US)", _settings.Layout == PhysicalLayout.Ansi, () => _settings.Layout = PhysicalLayout.Ansi));
        layout.DropDownItems.Add(Radio("JIS (Japanese)", _settings.Layout == PhysicalLayout.Jis, () => _settings.Layout = PhysicalLayout.Jis));
        menu.Items.Add(layout);

        menu.Items.Add(new ToolStripSeparator());

        var trackpad = new ToolStripMenuItem("Trackpad");
        trackpad.DropDownItems.Add(Check("Natural scrolling", TrackpadSettings.GetNaturalScrolling(), TrackpadSettings.SetNaturalScrolling, save: false));
        foreach (var (name, label) in TrackpadSettings.Toggles)
        {
            string key = name;
            trackpad.DropDownItems.Add(Check(label, TrackpadSettings.Get(key), on => TrackpadSettings.Set(key, on), save: false));
        }

        trackpad.DropDownItems.Add(new ToolStripSeparator());
        trackpad.DropDownItems.Add("Windows touchpad settings", null, (_, _) => OpenUri("ms-settings:devices-touchpad"));
        trackpad.DropDownItems.Add("Driver control panel (battery, haptics)...", null, (_, _) => OpenDriverPanel());
        menu.Items.Add(trackpad);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Check("Start with Windows", Autostart.IsEnabled(), Autostart.Set, save: false));
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
    }

    private ToolStripMenuItem Check(string text, bool value, Action<bool> apply, bool save = true)
    {
        var item = new ToolStripMenuItem(text) { Checked = value, CheckOnClick = true };
        item.CheckedChanged += (_, _) =>
        {
            apply(item.Checked);
            if (save)
            {
                SettingsStore.Save(_settings);
            }
        };
        return item;
    }

    private ToolStripMenuItem Radio(string text, bool selected, Action apply)
    {
        var item = new ToolStripMenuItem(text) { Checked = selected };
        item.Click += (_, _) =>
        {
            apply();
            SettingsStore.Save(_settings);
        };
        return item;
    }

    private static void OpenUri(string uri) =>
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });

    private static void OpenDriverPanel()
    {
        string[] candidates =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "MT2FW11-arm64", "AmtPtpControlPanel.WinUI3-arm64.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AmtPtpControlPanel", "AmtPtpControlPanel.WinUI3.exe"),
        ];

        string? found = Array.Find(candidates, File.Exists);
        if (found is null)
        {
            MessageBox.Show("Driver control panel not found. Download it from the MagicTrackpad2ForWindows releases page.", "OpenMagic");
            return;
        }

        Process.Start(new ProcessStartInfo(found) { UseShellExecute = true });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hook.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
        }

        base.Dispose(disposing);
    }
}
