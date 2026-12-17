namespace CopySyncGUI.ViewModels;

/// <summary>The dialogs and window services the view model needs, implemented by the main window.</summary>
public interface IUiService
{
    string? PickFolder(string title, string? initial);
    string? PickSaveFile(string title, string? initial, string filter);
    string? PickOpenFile(string title, string filter);

    /// <summary>Yes/no question. <paramref name="danger"/> makes No the default.</summary>
    bool Confirm(string title, string message, bool danger);

    void ShowMessage(string title, string message, bool error = false);

    /// <summary>Asks for a favorite's name and description. Null when cancelled.</summary>
    (string Name, string Description)? AskFavorite(string title, string name, string description);

    /// <summary>Asks for a robocopy command to import. Null when cancelled.</summary>
    string? AskCommand();

    void SetClipboard(string text);
}
