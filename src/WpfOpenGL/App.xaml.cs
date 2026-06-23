using System.Windows;
using System.Windows.Threading;

namespace WpfOpenGL;

/// <summary>
/// Interaction logic for App.xaml. Shows the window normally, or — with
/// <c>--capture &lt;path&gt; [--demo N]</c> — renders a few frames off-screen, saves the GL framebuffer
/// to a PNG and exits.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new MainWindow();
        var capturePath = PathFrom(e.Args);

        if (capturePath is null)
        {
            window.Show();
            return;
        }

        if (TryGetDemoIndex(e.Args, out var index))
            window.SelectDemo(index);

        window.RequestCapture(capturePath);

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = 60;
        window.Top = 60;
        window.ShowInTaskbar = false;
        window.Show();

        // Safety net: never hang if the GL render loop fails to fire.
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        timeout.Tick += (_, _) =>
        {
            timeout.Stop();
            Console.WriteLine($"Timed out. GL frames rendered: {window.FrameCount}");
            Shutdown();
        };
        timeout.Start();
    }

    private static string? PathFrom(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i] == "--capture")
                return args[i + 1];
        return null;
    }

    private static bool TryGetDemoIndex(string[] args, out int index)
    {
        index = 0;
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i] == "--demo" && int.TryParse(args[i + 1], out index))
                return true;
        return false;
    }
}
