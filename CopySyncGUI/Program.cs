using CopySyncGUI.Services;
using Velopack;

namespace CopySyncGUI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Must be the first thing to run: handles Velopack's install/update/uninstall hooks
        // and may exit the process. Don't swallow exceptions here.
        VelopackApp.Build().Run();

        BackgroundUpdate.Start();

        var app = new App();
        app.InitializeComponent();
        app.Run();

        // A downloaded update is installed after the app has closed, so the next start runs it.
        BackgroundUpdate.ApplyOnExit();
    }
}
