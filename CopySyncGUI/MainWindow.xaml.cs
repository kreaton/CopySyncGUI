using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CopySyncGUI.Services;
using CopySyncGUI.ViewModels;
using CopySyncGUI.Views;
using Microsoft.Win32;

namespace CopySyncGUI;

public partial class MainWindow : Window, IUiService
{
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel(new FavoritesStore(), this);
        DataContext = _vm;

        var state = _vm.LoadWindowState();
        if (state.WindowWidth is > 600 and var w && state.WindowHeight is > 400 and var h)
        {
            Width = Math.Min(w, SystemParameters.WorkArea.Width);
            Height = Math.Min(h, SystemParameters.WorkArea.Height);
        }
        if (state.WindowMaximized)
            WindowState = WindowState.Maximized;

        _vm.Output.CollectionChanged += Output_CollectionChanged;
        _vm.PropertyChanged += (_, e) =>
        {
            // The output tab may only just have become visible; scroll once layout is done.
            if (e.PropertyName == nameof(MainViewModel.IsRunning))
                Dispatcher.BeginInvoke(ScrollOutputToEnd, System.Windows.Threading.DispatcherPriority.ContextIdle);
        };
    }

    private void ScrollOutputToEnd()
    {
        if (AutoScroll.IsChecked == true && _vm.Output.Count > 0)
            OutputList.ScrollIntoView(_vm.Output[^1]);
    }

    private void Output_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && AutoScroll.IsChecked == true && _vm.Output.Count > 0)
            Dispatcher.BeginInvoke(ScrollOutputToEnd, System.Windows.Threading.DispatcherPriority.Background);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_vm.IsJobRunning)
        {
            if (!Confirm("Job is running", "A robocopy job is still running. Stop it and close?", danger: true))
            {
                e.Cancel = true;
                return;
            }
            _vm.StopIfRunning();
        }
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        _vm.SaveState(bounds.Width, bounds.Height, WindowState == WindowState.Maximized);
        base.OnClosing(e);
    }

    // ───────────── Event handlers ─────────────

    private void About_Click(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();

    private void FavoritesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemUnderMouse(e) is FavoriteItemViewModel fav)
            _vm.LoadFavoriteCommand.Execute(fav);
    }

    private void ScenarioList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemUnderMouse(e) is Models.Scenario scenario)
            _vm.ApplyScenarioCommand.Execute(scenario);
    }

    private static object? ItemUnderMouse(MouseButtonEventArgs e) =>
        (e.OriginalSource as DependencyObject) is { } d &&
        ItemsControl.ContainerFromElement(e.Source as ItemsControl, d) is ListBoxItem item
            ? item.DataContext
            : null;

    private void FavoritesMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: { } menu } button)
        {
            menu.DataContext = DataContext;
            menu.PlacementTarget = button;
            menu.IsOpen = true;
        }
    }

    private void FolderBox_PreviewDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void FolderBox_PreviewDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths)
            return;
        var path = paths[0];
        if (File.Exists(path))
            path = Path.GetDirectoryName(path) ?? path;
        if (sender == SourceBox)
            _vm.Source = path;
        else
            _vm.Destination = path;
        e.Handled = true;
    }

    private void OutputList_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            var lines = OutputList.SelectedItems.Cast<OutputLine>()
                .OrderBy(l => _vm.Output.IndexOf(l))
                .Select(l => l.Text);
            SetClipboard(string.Join(Environment.NewLine, lines));
            e.Handled = true;
        }
    }

    // ───────────── IUiService ─────────────

    public string? PickFolder(string title, string? initial)
    {
        var dialog = new OpenFolderDialog { Title = title };
        var start = string.IsNullOrWhiteSpace(initial) ? null : Environment.ExpandEnvironmentVariables(initial.Trim('"'));
        if (start is not null && Directory.Exists(start))
            dialog.InitialDirectory = start;
        return dialog.ShowDialog(this) == true ? dialog.FolderName : null;
    }

    public string? PickSaveFile(string title, string? initial, string filter)
    {
        var dialog = new SaveFileDialog { Title = title, Filter = filter, OverwritePrompt = false };
        if (!string.IsNullOrWhiteSpace(initial))
        {
            var expanded = Environment.ExpandEnvironmentVariables(initial.Trim('"'));
            dialog.FileName = Path.GetFileName(expanded);
            var dir = Path.GetDirectoryName(expanded);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                dialog.InitialDirectory = dir;
        }
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    public string? PickOpenFile(string title, string filter)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter };
        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    public bool Confirm(string title, string message, bool danger) =>
        MessageBox.Show(this, message, title, MessageBoxButton.YesNo,
            danger ? MessageBoxImage.Warning : MessageBoxImage.Question,
            danger ? MessageBoxResult.No : MessageBoxResult.Yes) == MessageBoxResult.Yes;

    public void ShowMessage(string title, string message, bool error = false) =>
        MessageBox.Show(this, message, title, MessageBoxButton.OK, error ? MessageBoxImage.Error : MessageBoxImage.Information);

    public (string Name, string Description)? AskFavorite(string title, string name, string description)
    {
        var dialog = new FavoriteDialog(title, name, description) { Owner = this };
        return dialog.ShowDialog() == true ? (dialog.FavoriteName, dialog.FavoriteDescription) : null;
    }

    public string? AskCommand()
    {
        var dialog = new ImportCommandDialog { Owner = this };
        return dialog.ShowDialog() == true ? dialog.CommandText : null;
    }

    public void SetClipboard(string text)
    {
        try { Clipboard.SetText(text); }
        catch (System.Runtime.InteropServices.COMException) { /* clipboard busy; try once more */ Clipboard.SetDataObject(text, true); }
    }
}
