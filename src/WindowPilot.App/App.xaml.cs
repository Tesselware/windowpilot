using System.Windows;

namespace WindowPilot.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow
        {
            Topmost = e.Args.Any(argument => string.Equals(argument, "--qa-topmost", StringComparison.OrdinalIgnoreCase))
        };
        MainWindow = window;
        window.Show();
    }
}
