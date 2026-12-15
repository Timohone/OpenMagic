using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace OpenMagic;

/// <summary>Haptic click of the Magic Trackpad, as offered by the MagicTrackpad2ForWindows control panel.</summary>
public enum ClickFeel
{
    /// <summary>No haptic click at all: the trackpad can no longer be pressed, use tap to click.</summary>
    Off,
    /// <summary>Medium strength with the loud part of the haptic pulse removed ("silent clicking").</summary>
    Silent,
    Light,
    Medium,
    Firm,
}

/// <summary>
/// Reads and changes the click feel through the trackpad driver's settings. The driver keeps them in HKLM,
/// so changing them starts OpenMagic once elevated with a fixed preset name; the app itself never runs as admin.
/// </summary>
internal static class TrackpadClick
{
    public const string Argument = "--set-click";

    private static readonly TimeSpan ApplyTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RequestLifetime = TimeSpan.FromMinutes(5);
    private static readonly string RequestFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenMagic", "click-request.txt");
    private const string UsbKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\WUDF\Services\AmtPtpDeviceUsbUm\Parameters";
    private const string BluetoothKey = @"SYSTEM\CurrentControlSet\Services\AmtPtpHidFilter\Parameters";
    private const string PipeName = "AmtPtpControlPanelUsbUmInterface";
    private const string ControlDevice = @"\\.\AmtPtpControlDeviceUm";
    private const byte CommandReloadSettings = 0x00;
    private const uint IoctlReloadSettings = (0x22u << 16) | (0x800u << 2);

    /// <summary>Driver values (ButtonDisabled, FeedbackClick, FeedbackRelease) for each preset.</summary>
    internal static (int Disabled, int Click, int Release) Values(ClickFeel feel) => feel switch
    {
        ClickFeel.Off => (1, 0x000000, 0x000000),
        ClickFeel.Silent => (0, 0x000017, 0x000014),
        ClickFeel.Light => (0, 0x040415, 0x000010),
        ClickFeel.Medium => (0, 0x060617, 0x000014),
        _ => (0, 0x08081E, 0x020218),
    };

    /// <summary>Maps stored driver values back to a preset, or null for values set some other way.</summary>
    internal static ClickFeel? FromValues(int disabled, int click, int release)
    {
        if (disabled != 0)
        {
            return ClickFeel.Off;
        }

        foreach (ClickFeel feel in Enum.GetValues<ClickFeel>())
        {
            if (feel != ClickFeel.Off && Values(feel) == (0, click, release))
            {
                return feel;
            }
        }

        return null;
    }

    public static bool IsDriverInstalled
    {
        get
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(UsbKey) ?? Registry.LocalMachine.OpenSubKey(BluetoothKey);
            return key is not null;
        }
    }

    /// <summary>Null when the driver is not installed or uses custom values; Firm (the driver default) when it has no values yet.</summary>
    public static ClickFeel? Read()
    {
        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(UsbKey) ?? Registry.LocalMachine.OpenSubKey(BluetoothKey);
        if (key is null)
        {
            return null;
        }

        if (key.GetValue("FeedbackClick") is not int click)
        {
            return ClickFeel.Firm;
        }

        int disabled = key.GetValue("ButtonDisabled") is int d ? d : 0;
        int release = key.GetValue("FeedbackRelease") is int r ? r : 0;
        return FromValues(disabled, click, release);
    }

    /// <summary>
    /// Asks for elevation and applies the preset. True only once the driver settings really hold it: elevation
    /// tools such as Admin By Request relaunch the program themselves, so the exit code proves nothing and the
    /// arguments might get lost. The preset is therefore also left in a short-lived request file.
    /// </summary>
    public static async Task<bool> ChangeAsync(ClickFeel feel)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RequestFile)!);
            await File.WriteAllTextAsync(RequestFile, feel.ToString()).ConfigureAwait(false);

            var start = new ProcessStartInfo(Environment.ProcessPath!, $"{Argument} {feel}") { UseShellExecute = true, Verb = "runas" };
            using Process? process = Process.Start(start);
            if (process is not null)
            {
                await process.WaitForExitAsync().ConfigureAwait(false);
            }
        }
        catch (Win32Exception)
        {
            // Cancelled, or an elevation tool took over and starts the program itself: the check below decides.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        for (var waited = Stopwatch.StartNew(); waited.Elapsed < ApplyTimeout;)
        {
            if (Read() == feel)
            {
                DeleteRequest();
                return true;
            }

            await Task.Delay(250).ConfigureAwait(false);
        }

        return false;
    }

    /// <summary>The preset waiting to be applied, if this process is elevated and the request is recent.</summary>
    public static string? TakeRequest()
    {
        if (!Environment.IsPrivilegedProcess)
        {
            return null;
        }

        try
        {
            var file = new FileInfo(RequestFile);
            if (!file.Exists)
            {
                return null;
            }

            bool usable = IsFresh(file.LastWriteTimeUtc, DateTime.UtcNow) && file.Length <= 16;
            string? preset = usable ? File.ReadAllText(RequestFile) : null;
            file.Delete();
            return preset;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void DeleteRequest()
    {
        try
        {
            File.Delete(RequestFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // It expires on its own.
        }
    }

    internal static bool IsFresh(DateTime written, DateTime now) => written <= now && now - written < RequestLifetime;
    /// <summary>Runs in the elevated process: writes the preset for USB and Bluetooth and tells the driver to reload.</summary>
    public static int ApplyElevated(string? argument)
    {
        // Exact preset names only: no numbers, no "A,B" flag combinations.
        if (argument is null || !Enum.GetNames<ClickFeel>().Contains(argument) || !Enum.TryParse(argument, out ClickFeel feel))
        {
            return 2;
        }

        var (disabled, click, release) = Values(feel);
        bool written = false;
        foreach (string path in new[] { UsbKey, BluetoothKey })
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(path, writable: true);
            if (key is null)
            {
                continue;
            }

            key.SetValue("ButtonDisabled", disabled, RegistryValueKind.DWord);
            key.SetValue("FeedbackClick", click, RegistryValueKind.DWord);
            key.SetValue("FeedbackRelease", release, RegistryValueKind.DWord);
            written = true;
        }

        if (!written)
        {
            return 1;
        }

        ReloadUsb();
        ReloadBluetooth();
        return 0;
    }

    private static void ReloadUsb()
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
            pipe.Connect(250);
            pipe.WriteByte(CommandReloadSettings);
            pipe.Flush();
            var response = new byte[2];
            _ = pipe.Read(response, 0, response.Length);
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
        }
    }

    private static void ReloadBluetooth()
    {
        using SafeFileHandle handle = Native.CreateFileW(ControlDevice, 0xC0000000, 3, 0, 3, 0, 0);
        if (!handle.IsInvalid)
        {
            uint unused = 0;
            Native.DeviceIoControl(handle, IoctlReloadSettings, 0, 0, ref unused, 0, out _, 0);
        }
    }
}
