using System.IO.Pipes;
using Microsoft.Win32.SafeHandles;

namespace OpenMagic;

/// <summary>Reads the Magic Trackpad battery level through the MagicTrackpad2ForWindows driver (USB pipe or Bluetooth control device).</summary>
internal static class BatteryReader
{
    private const string PipeName = "AmtPtpControlPanelUsbUmInterface";
    private const string ControlDevice = @"\\.\AmtPtpControlDeviceUm";
    private const byte CommandGetBattery = 0x01;
    private const uint IoctlGetBattery = (0x22u << 16) | (0x801u << 2);

    /// <summary>Returns 0-100, or null when the driver is not installed or no trackpad is connected.</summary>
    public static int? ReadTrackpad() => ReadUsb() ?? ReadBluetooth();

    internal static int? Normalize(uint value) => value <= 100 ? (int)value : null;

    private static int? ReadUsb()
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
            pipe.Connect(250);
            pipe.WriteByte(CommandGetBattery);
            pipe.Flush();

            var response = new byte[2];
            int read = 0;
            while (read < response.Length)
            {
                int n = pipe.Read(response, read, response.Length - read);
                if (n <= 0)
                {
                    return null;
                }

                read += n;
            }

            return response[0] == 0x00 ? Normalize(response[1]) : null;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static int? ReadBluetooth()
    {
        using SafeFileHandle handle = Native.CreateFileW(ControlDevice, 0xC0000000, 3, 0, 3, 0, 0);
        if (handle.IsInvalid)
        {
            return null;
        }

        uint level = 0;
        bool ok = Native.DeviceIoControl(handle, IoctlGetBattery, 0, 0, ref level, sizeof(uint), out _, 0);
        return ok ? Normalize(level) : null;
    }
}

/// <summary>Decides when to warn about a low battery: once per drop, re-armed after the level recovers.</summary>
internal sealed class BatteryAlert
{
    private const int RearmMargin = 5;
    private bool _alerted;

    public bool ShouldAlert(int? level, int thresholdPercent)
    {
        if (level is not int value || thresholdPercent <= 0)
        {
            return false;
        }

        if (value > thresholdPercent + RearmMargin)
        {
            _alerted = false;
            return false;
        }

        if (value <= thresholdPercent && !_alerted)
        {
            _alerted = true;
            return true;
        }

        return false;
    }
}
