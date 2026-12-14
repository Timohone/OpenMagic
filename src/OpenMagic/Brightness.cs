using System.Runtime.InteropServices;

namespace OpenMagic;

/// <summary>Changes the brightness of the primary monitor through DDC/CI (works if the monitor supports it).</summary>
internal static partial class Brightness
{
    private const int Step = 10;
    private static int _busy;

    public static void Change(int direction)
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                Apply(direction * Step);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
            {
                // Monitor does not support DDC/CI; ignore.
            }
            finally
            {
                Volatile.Write(ref _busy, 0);
            }
        });
    }

    private static void Apply(int delta)
    {
        IntPtr monitor = MonitorFromPoint(default, 1);
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out uint count) || count == 0)
        {
            return;
        }

        var monitors = new PhysicalMonitor[count];
        if (!GetPhysicalMonitorsFromHMONITOR(monitor, count, monitors))
        {
            return;
        }

        try
        {
            IntPtr handle = monitors[0].Handle;
            if (GetMonitorBrightness(handle, out uint min, out uint current, out uint max))
            {
                long target = Math.Clamp((long)current + delta, min, max);
                SetMonitorBrightness(handle, (uint)target);
            }
        }
        finally
        {
            DestroyPhysicalMonitors(count, monitors);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Unicode)]
    private unsafe struct PhysicalMonitor
    {
        public IntPtr Handle;
        public fixed char Description[128];
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [LibraryImport("user32.dll")]
    private static partial IntPtr MonitorFromPoint(Point pt, uint flags);

    [LibraryImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);

    [LibraryImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, [Out] PhysicalMonitor[] monitors);

    [LibraryImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorBrightness(IntPtr handle, out uint min, out uint current, out uint max);

    [LibraryImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetMonitorBrightness(IntPtr handle, uint value);

    [LibraryImport("dxva2.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyPhysicalMonitors(uint count, [In] PhysicalMonitor[] monitors);
}
