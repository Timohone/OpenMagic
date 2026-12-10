using System.Windows;

namespace OpenMagic;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\OpenMagic.SingleInstance", out bool isNew);
        if (!isNew)
        {
            return;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown, ThemeMode = ThemeMode.System };
        var tray = new TrayApp(showWindow: !args.Contains("--tray"));
        app.Exit += (_, _) => tray.Dispose();
        app.Run();
    }
}
