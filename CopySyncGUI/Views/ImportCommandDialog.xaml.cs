using System.Windows;

namespace CopySyncGUI.Views;

public partial class ImportCommandDialog : Window
{
    public ImportCommandDialog()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            // Offer what's on the clipboard when it looks like a robocopy command.
            try
            {
                var clip = Clipboard.ContainsText() ? Clipboard.GetText() : "";
                if (clip.Contains("robocopy", StringComparison.OrdinalIgnoreCase) && clip.Length < 4000)
                {
                    CommandBox.Text = clip.Trim();
                    CommandBox.SelectAll();
                }
            }
            catch (System.Runtime.InteropServices.COMException) { }
            CommandBox.Focus();
        };
    }

    public string CommandText => CommandBox.Text;

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        if (CommandBox.Text.Trim().Length > 0)
            DialogResult = true;
    }
}
