using System.Windows;

namespace OpenMagic;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // Elevated one-shot started by the settings window: apply a click preset and exit.
        if (args.Length == 2 && args[0] == TrackpadClick.Argument)
        {
            return TrackpadClick.ApplyElevated(args[1]);
        }

        // Elevation tools may drop the arguments; the request file then says what to do.
        if (TrackpadClick.TakeRequest() is string preset)
        {
            return TrackpadClick.ApplyElevated(preset);
        }
        using var mutex = new Mutex(initiallyOwned: true, @"Local\OpenMagic.SingleInstance", out bool isNew);
        if (!isNew)
        {
            return 0;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown, ThemeMode = ThemeMode.System };
        var tray = new TrayApp(showWindow: !args.Contains("--tray"));
        app.Exit += (_, _) => tray.Dispose();
        app.Run();
        return 0;
    }
}
