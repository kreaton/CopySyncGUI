using CopySyncGUI.Services;
using Velopack;

namespace CopySyncGUI;

internal static class Program
{
    /// <summary>The working folder for robocopy runs: never the app's own install folder.</summary>
    public static string JobWorkingFolder { get; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    [STAThread]
    private static void Main()
    {
        // Must be the first thing to run: handles Velopack's install/update/uninstall hooks
        // and may exit the process. Don't swallow exceptions here.
        VelopackApp.Build().Run();

        // Velopack starts the app with its install folder as the working folder. A robocopy started from here
        // (above all one in a console that stays open) would inherit it and block updates, which must rename that
        // folder. Start from the user's profile instead, like a new console does.
        Environment.CurrentDirectory = JobWorkingFolder;

        BackgroundUpdate.Start();

        var app = new App();
        app.InitializeComponent();
        app.Run();

        // A downloaded update is installed after the app has closed, so the next start runs it.
        BackgroundUpdate.ApplyOnExit();
    }
}
