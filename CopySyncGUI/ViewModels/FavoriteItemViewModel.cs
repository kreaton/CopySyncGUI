using CommunityToolkit.Mvvm.ComponentModel;
using CopySyncGUI.Models;
using CopySyncGUI.Services;

namespace CopySyncGUI.ViewModels;

/// <summary>A favorite in the side list.</summary>
public sealed partial class FavoriteItemViewModel(Favorite model) : ObservableObject
{
    public Favorite Model { get; } = model;

    public string Name => Model.Name;
    public string Description => Model.Description;
    public string Folders => $"{Model.Settings.Source}  →  {Model.Settings.Destination}";
    public string Command => CommandBuilder.BuildCommandLine(Model.Settings);

    public bool IsDestructive =>
        Model.Settings.Options.GetValueOrDefault("MODE") is "/MIR" or "/MOVE" or "/MOV" ||
        Model.Settings.Options.ContainsKey("PURGE");

    public string LastRunText => Model.LastRun is { } t
        ? $"Last run {t:g} · {(Model.LastExitCode is { } c ? ExitCodes.Headline(c) : "")}"
        : "Never run";

    public bool LastRunFailed => Model.LastExitCode is { } c && ExitCodes.IsFailure(c);

    [ObservableProperty]
    private bool _isCurrent;

    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}
