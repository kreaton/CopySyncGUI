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
        PreReleaseNote.Visibility = BuildInfo.IsPreRelease ? Visibility.Visible : Visibility.Collapsed;
        RepoLink.NavigateUri = new Uri(BuildInfo.RepoUrl);
        RepoLinkText.Text = BuildInfo.RepoUrl.Replace("https://", "");
        LicenseLink.NavigateUri = new Uri(BuildInfo.RepoUrl + "/blob/main/LICENSE");
        CoffeeLink.NavigateUri = new Uri(BuildInfo.BuyMeACoffeeUrl);
        Loaded += (_, _) => CloseButton.Focus();
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        var manager = BackgroundUpdate.CreateManager();
        if (!manager.IsInstalled)
        {
            UpdateStatus.Text = "This copy isn't installed, so it can't update itself. Get the installer from GitHub.";
            return;
        }

        UpdateButton.IsEnabled = false;
        UpdateButton.Content = "Checking…";
        try
        {
            var update = await manager.CheckForUpdatesAsync();
            if (update is null)
            {
                UpdateStatus.Text = $"You have the latest version ({BuildInfo.Version}).";
                return;
            }
            if (MessageBox.Show(this, $"Version {update.TargetFullRelease.Version} is available. Download it and restart now?",
                    "Update available", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            UpdateButton.Content = "Downloading…";
            await manager.DownloadUpdatesAsync(update);
            manager.ApplyUpdatesAndRestart(update.TargetFullRelease);
        }
        catch (Exception ex)
        {
            UpdateStatus.Text = "Could not check for updates: " + ex.Message;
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
