using System.Windows;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace OpenMagic;

internal sealed class TrayApp : IDisposable
{
    private readonly Settings _settings = SettingsStore.Load();
    private readonly KeyboardHook _hook;
    private readonly Forms.NotifyIcon _tray;
    private readonly Drawing.Icon _icon = AppIcon.Create(32);
    private SettingsWindow? _window;

    public TrayApp(bool showWindow)
    {
        _hook = new KeyboardHook(new KeyRemapper(_settings));

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open OpenMagic", null, (_, _) => ShowSettings());
        var pause = new Forms.ToolStripMenuItem("Remapping active") { Checked = _settings.Enabled, CheckOnClick = true };
        pause.CheckedChanged += (_, _) =>
        {
            _settings.Enabled = pause.Checked;
            SettingsStore.Save(_settings);
        };
        menu.Opening += (_, _) => pause.Checked = _settings.Enabled;
        menu.Items.Add(pause);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Application.Current.Shutdown());

        _tray = new Forms.NotifyIcon { Icon = _icon, Text = "OpenMagic", Visible = true, ContextMenuStrip = menu };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                ShowSettings();
            }
        };

        if (showWindow)
        {
            ShowSettings();
        }
    }

    private void ShowSettings()
    {
        if (_window is { IsLoaded: true })
        {
            _window.Activate();
            return;
        }

        _window = new SettingsWindow(_settings);
        _window.Show();
    }

    public void Dispose()
    {
        _hook.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _icon.Dispose();
    }
}
