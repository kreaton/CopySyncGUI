using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using CopySyncGUI.Services;

namespace CopySyncGUI.Views;

/// <summary>About the app, with Check for updates.</summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();

        // An .ico holds several sizes; take the largest so the icon stays sharp at 64 px.
        var decoder = BitmapDecoder.Create(new Uri("pack://application:,,,/Resources/app.ico"),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        AppIcon.Source = decoder.Frames.MaxBy(f => f.PixelWidth);

        VersionText.Text = BuildInfo.Display;
        CreditText.Text = BuildInfo.Copyright;
        RepoLink.NavigateUri = new Uri(BuildInfo.RepoUrl);
        RepoLinkText.Text = BuildInfo.RepoUrl.Replace("https://", "");
        LicenseLink.NavigateUri = new Uri(BuildInfo.RepoUrl + "/blob/main/LICENSE");
        CoffeeLink.NavigateUri = new Uri(BuildInfo.BuyMeACoffeeUrl);
        Loaded += (_, _) => CloseButton.Focus();
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (!Updater.IsAvailable)
        {
            UpdateStatus.Text = "This copy isn't installed, so it can't update itself. Get the installer from GitHub.";
            return;
        }

        // This window can be closed while it waits for GitHub, so it holds on to the main window.
        Window mainWindow = Owner;
        UpdateButton.IsEnabled = false;
        UpdateButton.Content = "Checking…";
        try
        {
            if (await Updater.DownloadLatestAsync() is not { } update)
            {
                UpdateStatus.Text = $"You have the latest version ({BuildInfo.Version}).";
                return;
            }

            if (Updater.IsAnotherCopyRunning())
            {
                UpdateStatus.Text = $"Version {update.Version} is ready. It installs when you close all open copies of the app.";
                return;
            }

            UpdateStatus.Text = $"Version {update.Version} is ready. It installs when you close the app.";
            if (MessageBox.Show(this, $"Version {update.Version} is ready. Do you want to restart the app and install it now?\n\nIf you choose No, it installs when you close the app.",
                    "Update available", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                Updater.CloseAndInstall(mainWindow);
        }
        catch (Exception ex)
        {
            UpdateStatus.Text = "Update failed: " + ex.Message;
        }
        finally
        {
            UpdateButton.Content = "Check for updates";
            UpdateButton.IsEnabled = true;
        }
    }

    private void Link_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
