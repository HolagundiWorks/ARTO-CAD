using Microsoft.UI.Xaml;

namespace Arto.Cad;

public sealed partial class App : Microsoft.UI.Xaml.Application
{
    private Window? window;
    public App() => InitializeComponent();
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var arguments = Environment.GetCommandLineArgs();
        if (arguments is not [_, "--project", var folder] || !Directory.Exists(folder))
        {
            var launcher = Sibling.Find(AppContext.BaseDirectory, "ArtoLauncher.exe", "Arto.Launcher");
            if (launcher is not null)
            {
                using var started = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(launcher)
                    { WorkingDirectory = Path.GetDirectoryName(launcher)! });
            }
            else System.Diagnostics.Trace.WriteLine("Open a project in ARTO Launcher to use Draft.");
            Exit();
            return;
        }
        window = new MainWindow(folder);
        window.Activate();
    }
}
