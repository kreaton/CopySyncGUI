using System.Windows;

namespace CopySyncGUI.Views;

public partial class FavoriteDialog : Window
{
    public FavoriteDialog(string title, string name, string description)
    {
        InitializeComponent();
        Title = title;
        NameBox.Text = name;
        DescriptionBox.Text = description;
        // Select the suggested name once the window is shown, so typing replaces it.
        ContentRendered += (_, _) =>
        {
            NameBox.Focus();
            System.Windows.Input.Keyboard.Focus(NameBox);
            NameBox.SelectAll();
        };
    }

    public string FavoriteName => NameBox.Text.Trim();
    public string FavoriteDescription => DescriptionBox.Text.Trim();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (FavoriteName.Length == 0)
        {
            NameBox.Focus();
            return;
        }
        DialogResult = true;
    }
}
