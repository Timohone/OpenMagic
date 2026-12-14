using System.Windows;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace OpenMagic;

internal sealed class TrayApp : IDisposable
{
    private readonly Settings _settings = SettingsStore.Load();
    private readonly KeyboardHook _hook;
    private readonly Forms.NotifyIcon _tray;
    private readonly Drawing.Icon _icon = AppIcon.Create(32);
    private readonly BatteryAlert _trackpadAlert = new();
    private readonly BatteryAlert _keyboardAlert = new();
    private readonly DispatcherTimer _timer;
    private SettingsWindow? _window;

    public TrayApp(bool showWindow)
    {
        _hook = new KeyboardHook(new KeyRemapper(_settings)
        {
            OnBrightness = Brightness.Change,
            OnMinimize = Native.MinimizeForeground,
            OnLock = () => Native.LockWorkStation(),
        });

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

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += (_, _) => CheckBattery();
        _timer.Start();
        CheckBattery();

        if (showWindow)
        {
            ShowSettings();
        }
    }

    private void CheckBattery()
    {
        int? trackpad = BatteryReader.ReadTrackpad();
        int? keyboard = KeyboardBattery.Read();
        _tray.Text = TrayText(trackpad, keyboard);
        Warn(_trackpadAlert, trackpad, "Trackpad");
        Warn(_keyboardAlert, keyboard, "Keyboard");
    }

    internal static string TrayText(int? trackpad, int? keyboard)
    {
        var parts = new List<string>();
        if (trackpad is int t)
        {
            parts.Add($"Trackpad {t} %");
        }

        if (keyboard is int k)
        {
            parts.Add($"Keyboard {k} %");
        }

        return parts.Count == 0 ? "OpenMagic" : $"OpenMagic - {string.Join(", ", parts)}";
    }

    private void Warn(BatteryAlert alert, int? level, string device)
    {
        if (alert.ShouldAlert(level, _settings.BatteryAlertPercent))
        {
            _tray.ShowBalloonTip(5000, $"{device} battery low", $"{level} % left. Time to charge.", Forms.ToolTipIcon.Warning);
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
        _timer.Stop();
        _hook.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _icon.Dispose();
    }
}
