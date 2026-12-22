using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CopySyncGUI.Models;
using CopySyncGUI.Services;

namespace CopySyncGUI.ViewModels;

public sealed record CategoryItem(string Name, string Description, string Icon);

public enum OutputKind { Normal, Command, Error, Extra, Summary }

/// <summary>
/// One line of robocopy output. A class, not a record: many lines are equal (blank lines,
/// rulers), and ScrollIntoView and selection need each line to be its own item.
/// </summary>
public sealed class OutputLine(string text, OutputKind kind)
{
    public string Text { get; } = text;
    public OutputKind Kind { get; } = kind;
}

public sealed partial class MainViewModel : ObservableObject
{
    public const string AllCategory = "All options";
    public const string ActiveCategory = "Switched on";
    private const int MaxOutputLines = 200_000;

    private readonly FavoritesStore _store;
    private readonly IUiService _ui;
    private readonly RobocopyRunner _runner = new();
    private readonly ConcurrentQueue<OutputLine> _pending = new();
    private readonly DispatcherTimer _flushTimer;
    private readonly Stopwatch _stopwatch = new();
    private bool _loading;
    private double _pendingProgress = -1;
    private bool _outputTruncated;
    private string? _lastLogPath;

    public MainViewModel(FavoritesStore store, IUiService ui)
    {
        _store = store;
        _ui = ui;

        Options = OptionCatalog.All.Select(d => new OptionViewModel(d, OnSettingsChanged)).ToList();
        Categories =
        [
            new(ActiveCategory, "Only the options that are switched on in this job.", ""),
            .. OptionCatalog.Categories.Select(c => new CategoryItem(c, OptionCatalog.CategoryDescriptions[c], CategoryIcon(c))),
            new(AllCategory, "Every option robocopy has, in one list.", ""),
        ];
        _selectedCategory = Categories[1];

        OptionsView = CollectionViewSource.GetDefaultView(Options);
        OptionsView.Filter = FilterOption;

        foreach (var f in _store.LoadFavorites())
            Favorites.Add(new FavoriteItemViewModel(f));
        FavoritesView = CollectionViewSource.GetDefaultView(Favorites);
        FavoritesView.Filter = o => o is FavoriteItemViewModel f &&
            (string.IsNullOrWhiteSpace(FavoriteFilter) ||
             f.Name.Contains(FavoriteFilter, StringComparison.OrdinalIgnoreCase) ||
             f.Description.Contains(FavoriteFilter, StringComparison.OrdinalIgnoreCase) ||
             f.Folders.Contains(FavoriteFilter, StringComparison.OrdinalIgnoreCase));

        _runner.LineReceived += line => _pending.Enqueue(new OutputLine(line, Classify(line)));
        _runner.ProgressReceived += pct => Interlocked.Exchange(ref _pendingProgress, pct);
        _flushTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(120), DispatcherPriority.Background, (_, _) => Flush(),
            Dispatcher.CurrentDispatcher);

        var state = _store.LoadState();
        var startFavorite = Favorites.FirstOrDefault(f => f.Model.Id == state.LastFavoriteId);
        CurrentFavorite = startFavorite;
        ApplySettings(state.LastSettings ?? DefaultSettings());
    }

    // ───────────────────────── Job ─────────────────────────

    public List<OptionViewModel> Options { get; }
    public IReadOnlyList<CategoryItem> Categories { get; }
    public ICollectionView OptionsView { get; }
    public IReadOnlyList<Scenario> Scenarios => Models.Scenarios.All;

    [ObservableProperty] private string _source = "";
    [ObservableProperty] private string _destination = "";
    [ObservableProperty] private string _fileFilters = "";
    [ObservableProperty] private string _extraArguments = "";
    [ObservableProperty] private string _commandPreview = "";
    // Null when the list has no selection (Ctrl+click deselects); the options list then shows all options.
    [ObservableProperty] private CategoryItem? _selectedCategory;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private OptionViewModel? _selectedOption;
    [ObservableProperty] private Scenario? _selectedScenario;
    [ObservableProperty] private bool _isDirty;
    [ObservableProperty] private int _activeCount;

    public ObservableCollection<JobIssue> Issues { get; } = [];

    public bool HasErrors => Issues.Any(i => i.Level == IssueLevel.Error);

    partial void OnSourceChanged(string value) => OnSettingsChanged();
    partial void OnDestinationChanged(string value) => OnSettingsChanged();
    partial void OnFileFiltersChanged(string value) => OnSettingsChanged();
    partial void OnExtraArgumentsChanged(string value) => OnSettingsChanged();
    partial void OnSelectedCategoryChanged(CategoryItem? value) => OptionsView.Refresh();

    partial void OnSearchTextChanged(string value) => OptionsView.Refresh();

    private bool FilterOption(object o)
    {
        if (o is not OptionViewModel opt)
            return false;
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var q = SearchText.Trim();
            return opt.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                   opt.Summary.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                   opt.DisplaySwitch.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                   opt.Definition.Details.Contains(q, StringComparison.OrdinalIgnoreCase);
        }
        return (SelectedCategory?.Name ?? AllCategory) switch
        {
            AllCategory => true,
            ActiveCategory => opt.IsActive,
            var c => opt.Category == c,
        };
    }

    public JobSettings BuildSettings()
    {
        var s = new JobSettings
        {
            Source = Source.Trim(),
            Destination = Destination.Trim(),
            FileFilters = CommandParser.Tokenize(FileFilters).Where(t => t.Length > 0 && t != "*.*").ToList(),
            ExtraArguments = ExtraArguments.Trim(),
        };
        foreach (var o in Options)
            o.SaveTo(s);
        return s;
    }

    private void ApplySettings(JobSettings s)
    {
        _loading = true;
        try
        {
            Source = s.Source;
            Destination = s.Destination;
            FileFilters = string.Join(' ', s.FileFilters.Select(CommandBuilder.Quote));
            ExtraArguments = s.ExtraArguments;
            foreach (var o in Options)
                o.LoadFrom(s);
        }
        finally
        {
            _loading = false;
        }
        OnSettingsChanged();
        OptionsView.Refresh();
    }

    private static JobSettings DefaultSettings() => new()
    {
        Options = new(StringComparer.OrdinalIgnoreCase) { ["SUBDIRS"] = "/E", ["R"] = "3", ["W"] = "5", ["FFT"] = "" },
    };

    private void OnSettingsChanged()
    {
        if (_loading)
            return;
        var s = BuildSettings();
        CommandPreview = CommandBuilder.BuildCommandLine(s, now: DateTime.Now);

        Issues.Clear();
        foreach (var issue in JobValidator.Check(s).OrderByDescending(i => i.Level))
            Issues.Add(issue);
        OnPropertyChanged(nameof(HasErrors));

        ActiveCount = Options.Count(o => o.IsActive);
        // Compare the commands they build: the same job is the same command, whatever order the options were saved in.
        IsDirty = CurrentFavorite is not null &&
                  CommandBuilder.BuildCommandLine(s) != CommandBuilder.BuildCommandLine(CurrentFavorite.Model.Settings);
        OnPropertyChanged(nameof(WindowTitle));

        RunCommand.NotifyCanExecuteChanged();
        DryRunCommand.NotifyCanExecuteChanged();
        RunInTerminalCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void BrowseSource()
    {
        var path = _ui.PickFolder("Choose the source folder (copy from)", Source);
        if (path is not null)
            Source = path;
    }

    [RelayCommand]
    private void BrowseDestination()
    {
        var path = _ui.PickFolder("Choose the destination folder (copy to)", Destination);
        if (path is not null)
            Destination = path;
    }

    [RelayCommand]
    private void SwapFolders() => (Source, Destination) = (Destination, Source);

    [RelayCommand]
    private void BrowseLogFile(OptionViewModel? option)
    {
        if (option is null)
            return;
        var path = _ui.PickSaveFile("Log file", option.Value, "Log files (*.log;*.txt)|*.log;*.txt|All files|*.*");
        if (path is not null)
        {
            option.Value = path;
            option.IsEnabled = true;
        }
    }

    [RelayCommand]
    private void ShowCategory(string name)
    {
        SearchText = "";
        SelectedCategory = Categories.First(c => c.Name == name);
    }

    [RelayCommand]
    private void NewJob()
    {
        if (!ConfirmDiscard())
            return;
        CurrentFavorite = null;
        ApplySettings(DefaultSettings());
        StatusText = "New job.";
    }

    [RelayCommand]
    private void ApplyScenario(Scenario? scenario)
    {
        scenario ??= SelectedScenario;
        if (scenario is null)
            return;
        CurrentFavorite = null;
        ApplySettings(scenario.CreateSettings(Source, Destination));
        SelectedCategory = Categories[0];
        StatusText = $"Scenario \"{scenario.Name}\" applied. Your folders were kept; check the options and run.";
    }

    [RelayCommand]
    private void ImportCommand()
    {
        var text = _ui.AskCommand();
        if (string.IsNullOrWhiteSpace(text))
            return;
        var settings = CommandParser.Parse(text);
        CurrentFavorite = null;
        ApplySettings(settings);
        SelectedCategory = Categories[0];
        StatusText = settings.ExtraArguments.Length > 0
            ? $"Command imported. Not recognised, kept as extra arguments: {settings.ExtraArguments}"
            : "Command imported.";
    }

    [RelayCommand]
    private void CopyCommand()
    {
        _ui.SetClipboard(CommandPreview);
        StatusText = "Command copied to the clipboard.";
    }

    // ───────────────────────── Favorites ─────────────────────────

    public ObservableCollection<FavoriteItemViewModel> Favorites { get; } = [];
    public ICollectionView FavoritesView { get; }

    [ObservableProperty] private string _favoriteFilter = "";
    [ObservableProperty] private FavoriteItemViewModel? _selectedFavorite;
    [ObservableProperty] private FavoriteItemViewModel? _currentFavorite;

    partial void OnFavoriteFilterChanged(string value) => FavoritesView.Refresh();

    partial void OnCurrentFavoriteChanged(FavoriteItemViewModel? oldValue, FavoriteItemViewModel? newValue)
    {
        if (oldValue is not null) oldValue.IsCurrent = false;
        if (newValue is not null) newValue.IsCurrent = true;
        OnPropertyChanged(nameof(WindowTitle));
        SaveFavoriteCommand.NotifyCanExecuteChanged();
    }

    public string WindowTitle => CurrentFavorite is null
        ? "CopySyncGUI"
        : $"{CurrentFavorite.Name}{(IsDirty ? " •" : "")} – CopySyncGUI";

    [RelayCommand]
    private void LoadFavorite(FavoriteItemViewModel? item)
    {
        item ??= SelectedFavorite;
        if (item is null || item == CurrentFavorite && !IsDirty)
            return;
        if (item != CurrentFavorite && !ConfirmDiscard())
            return;
        CurrentFavorite = item;
        ApplySettings(item.Model.Settings.Clone());
        SelectedCategory = Categories[0];
        StatusText = $"Loaded \"{item.Name}\".";
    }

    [RelayCommand]
    private async Task RunFavorite(FavoriteItemViewModel? item)
    {
        if (item is null || IsRunning)
            return;
        if (item != CurrentFavorite || IsDirty)
        {
            if (!ConfirmDiscard())
                return;
            CurrentFavorite = item;
            ApplySettings(item.Model.Settings.Clone());
        }
        await RunJobAsync(dryRun: false);
    }

    private bool CanSaveFavorite() => CurrentFavorite is not null;

    [RelayCommand(CanExecute = nameof(CanSaveFavorite))]
    private void SaveFavorite()
    {
        if (CurrentFavorite is null)
        {
            SaveFavoriteAs();
            return;
        }
        CurrentFavorite.Model.Settings = BuildSettings();
        PersistFavorites();
        CurrentFavorite.Refresh();
        OnSettingsChanged();
        StatusText = $"Saved \"{CurrentFavorite.Name}\".";
    }

    [RelayCommand]
    private void SaveFavoriteAs()
    {
        var suggested = CurrentFavorite?.Name is { } n ? n + " (copy)" : SuggestName();
        var answer = _ui.AskFavorite("Save as favorite", suggested, CurrentFavorite?.Description ?? "");
        if (answer is null)
            return;
        var fav = new Favorite { Name = answer.Value.Name, Description = answer.Value.Description, Settings = BuildSettings() };
        var item = new FavoriteItemViewModel(fav);
        Favorites.Add(item);
        PersistFavorites();
        CurrentFavorite = item;
        SelectedFavorite = item;
        OnSettingsChanged();
        StatusText = $"Saved \"{fav.Name}\" as a favorite.";
    }

    [RelayCommand]
    private void EditFavorite(FavoriteItemViewModel? item)
    {
        item ??= SelectedFavorite;
        if (item is null)
            return;
        var answer = _ui.AskFavorite("Rename favorite", item.Name, item.Description);
        if (answer is null)
            return;
        item.Model.Name = answer.Value.Name;
        item.Model.Description = answer.Value.Description;
        item.Refresh();
        PersistFavorites();
        OnPropertyChanged(nameof(WindowTitle));
    }

    [RelayCommand]
    private void DuplicateFavorite(FavoriteItemViewModel? item)
    {
        item ??= SelectedFavorite;
        if (item is null)
            return;
        var copy = new Favorite
        {
            Name = item.Name + " (copy)",
            Description = item.Description,
            Settings = item.Model.Settings.Clone(),
        };
        var vm = new FavoriteItemViewModel(copy);
        Favorites.Insert(Favorites.IndexOf(item) + 1, vm);
        PersistFavorites();
        SelectedFavorite = vm;
    }

    [RelayCommand]
    private void DeleteFavorite(FavoriteItemViewModel? item)
    {
        item ??= SelectedFavorite;
        if (item is null)
            return;
        if (!_ui.Confirm("Delete favorite", $"Delete the favorite \"{item.Name}\"?\n\nOnly the saved settings are removed, no files.", danger: false))
            return;
        Favorites.Remove(item);
        if (CurrentFavorite == item)
            CurrentFavorite = null;
        PersistFavorites();
        OnSettingsChanged();
    }

    [RelayCommand]
    private void MoveFavoriteUp(FavoriteItemViewModel? item) => MoveFavorite(item, -1);

    [RelayCommand]
    private void MoveFavoriteDown(FavoriteItemViewModel? item) => MoveFavorite(item, +1);

    private void MoveFavorite(FavoriteItemViewModel? item, int delta)
    {
        item ??= SelectedFavorite;
        if (item is null)
            return;
        int i = Favorites.IndexOf(item), j = i + delta;
        if (j < 0 || j >= Favorites.Count)
            return;
        Favorites.Move(i, j);
        PersistFavorites();
        SelectedFavorite = item;
    }

    [RelayCommand]
    private void ExportFavorites()
    {
        var path = _ui.PickSaveFile("Export favorites", "CopySyncGUI favorites.json", "JSON files (*.json)|*.json");
        if (path is null)
            return;
        File.WriteAllText(path, FavoritesStore.Serialize(Favorites.Select(f => f.Model)));
        StatusText = $"Exported {Favorites.Count} favorite(s) to {path}.";
    }

    [RelayCommand]
    private void ImportFavorites()
    {
        var path = _ui.PickOpenFile("Import favorites", "JSON files (*.json)|*.json");
        if (path is null)
            return;
        try
        {
            var imported = FavoritesStore.Deserialize(File.ReadAllText(path));
            int added = 0;
            foreach (var f in imported)
            {
                if (Favorites.Any(x => x.Model.Id == f.Id))
                    f.Id = Guid.NewGuid();
                Favorites.Add(new FavoriteItemViewModel(f));
                added++;
            }
            PersistFavorites();
            StatusText = $"Imported {added} favorite(s).";
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            _ui.ShowMessage("Import favorites", $"Could not read {path}:\n{ex.Message}", error: true);
        }
    }

    [RelayCommand]
    private void OpenDataFolder()
    {
        Directory.CreateDirectory(_store.Folder);
        Process.Start(new ProcessStartInfo(_store.Folder) { UseShellExecute = true });
    }

    private void PersistFavorites()
    {
        try
        {
            _store.SaveFavorites(Favorites.Select(f => f.Model));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _ui.ShowMessage("Save favorites", $"Could not save favorites:\n{ex.Message}", error: true);
        }
    }

    private string SuggestName()
    {
        string Leaf(string p)
        {
            var n = Path.GetFileName(CommandBuilder.NormalizeFolder(p));
            return string.IsNullOrEmpty(n) ? p.TrimEnd('\\', ':') : n;
        }
        if (string.IsNullOrWhiteSpace(Source) || string.IsNullOrWhiteSpace(Destination))
            return "My job";
        var mode = Options.First(o => o.Id == "MODE").SelectedChoice?.Token switch
        {
            "/MIR" => "Mirror",
            "/MOVE" or "/MOV" => "Move",
            _ => "Copy",
        };
        return $"{mode} {Leaf(Source)} to {Leaf(Destination)}";
    }

    /// <summary>True when there are no unsaved changes, or the user doesn't mind losing them.</summary>
    private bool ConfirmDiscard() =>
        !IsDirty || CurrentFavorite is null ||
        _ui.Confirm("Unsaved changes", $"\"{CurrentFavorite.Name}\" has changes that are not saved. Continue without saving them?", danger: false);

    // ───────────────────────── Running ─────────────────────────

    public ObservableCollection<OutputLine> Output { get; } = [];

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private double _fileProgress;
    [ObservableProperty] private string _statusText = "Ready.";
    [ObservableProperty] private string _resultHeadline = "";
    [ObservableProperty] private string _resultDetails = "";
    [ObservableProperty] private bool _resultFailed;
    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private int _selectedTab;
    [ObservableProperty] private string _elapsed = "";
    [ObservableProperty] private bool _hasLogFile;

    private bool CanRun() => !IsRunning && !HasErrors;

    partial void OnIsRunningChanged(bool value)
    {
        RunCommand.NotifyCanExecuteChanged();
        DryRunCommand.NotifyCanExecuteChanged();
        RunInTerminalCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task Run() => RunJobAsync(dryRun: false);

    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task DryRun() => RunJobAsync(dryRun: true);

    [RelayCommand(CanExecute = nameof(IsRunning))]
    private void Stop()
    {
        _runner.Stop();
        StatusText = "Stopping…";
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private void RunInTerminal()
    {
        var settings = BuildSettings();
        if (!Prepare(settings, dryRun: false))
            return;
        var args = CommandBuilder.BuildArguments(settings, now: DateTime.Now);
        // cmd /k keeps the window open after robocopy, so its summary can be read.
        Process.Start(new ProcessStartInfo("cmd.exe", $"/k robocopy {args}")
        {
            UseShellExecute = true,
            WorkingDirectory = Program.JobWorkingFolder,   // not the install folder, which updates must be able to rename
        });
        StatusText = "Started in a console window.";
    }

    [RelayCommand]
    private void ClearOutput()
    {
        Output.Clear();
        HasResult = false;
        _outputTruncated = false;
    }

    [RelayCommand]
    private void CopyOutput() => _ui.SetClipboard(string.Join(Environment.NewLine, Output.Select(o => o.Text)));

    [RelayCommand]
    private void OpenLog()
    {
        if (_lastLogPath is not null && File.Exists(_lastLogPath))
            Process.Start(new ProcessStartInfo(_lastLogPath) { UseShellExecute = true });
    }

    /// <summary>Checks the folders and asks before anything that deletes files.</summary>
    private bool Prepare(JobSettings settings, bool dryRun)
    {
        var errors = JobValidator.Check(settings).Where(i => i.Level == IssueLevel.Error).ToList();
        if (errors.Count > 0)
        {
            _ui.ShowMessage("Can't run yet", string.Join("\n", errors.Select(e => "• " + e.Text)), error: true);
            return false;
        }

        var source = CommandBuilder.Expand(CommandBuilder.NormalizeFolder(settings.Source), DateTime.Now);
        if (settings.Source.Contains("CopySyncGUI_empty", StringComparison.OrdinalIgnoreCase))
        {
            // The fast-delete scenario mirrors an empty folder; make sure it exists and really is empty.
            Directory.CreateDirectory(source);
            if (Directory.EnumerateFileSystemEntries(source).Any())
            {
                _ui.ShowMessage("Fast delete", $"The helper folder {source} should be empty but isn't. Empty or delete it first.", error: true);
                return false;
            }
        }
        else if (!Directory.Exists(source))
        {
            _ui.ShowMessage("Source not found", $"The source folder doesn't exist or can't be reached:\n{source}", error: true);
            return false;
        }

        if (dryRun || settings.Options.ContainsKey("L"))
            return true;

        var mode = settings.Options.GetValueOrDefault("MODE") ?? "";
        var destination = CommandBuilder.Expand(settings.Destination, DateTime.Now);
        string? warning = null;
        if (settings.Source.Contains("CopySyncGUI_empty", StringComparison.OrdinalIgnoreCase))
            warning = $"EVERYTHING inside\n\n    {destination}\n\nwill be deleted permanently. It does not go to the Recycle Bin.";
        else if ((mode == "/MIR" && !settings.Options.ContainsKey("XX")) || settings.Options.ContainsKey("PURGE"))
            warning = $"Files and folders in\n\n    {destination}\n\nthat don't exist in\n\n    {source}\n\nwill be DELETED. Check that source and destination are the right way round.";
        else if (mode is "/MOVE" or "/MOV")
            warning = $"Files will be deleted from\n\n    {source}\n\nafter they have been copied to\n\n    {destination}";

        return warning is null ||
               _ui.Confirm("This job deletes files", warning + "\n\nTip: use Dry run first to see what would happen.\n\nRun it now?", danger: true);
    }

    private async Task RunJobAsync(bool dryRun)
    {
        if (IsRunning)
            return;
        var settings = BuildSettings();
        if (!Prepare(settings, dryRun))
            return;

        var now = DateTime.Now;
        var args = CommandBuilder.BuildArguments(settings, dryRun, now);
        _lastLogPath = FindLogPath(settings, now);
        HasLogFile = _lastLogPath is not null;
        if (_lastLogPath is not null && Path.GetDirectoryName(_lastLogPath) is { Length: > 0 } logDir)
        {
            try { Directory.CreateDirectory(logDir); } catch { /* robocopy will report it */ }
        }

        Output.Clear();
        _outputTruncated = false;
        Output.Add(new OutputLine("robocopy " + args, OutputKind.Command));
        if (dryRun)
            Output.Add(new OutputLine("Dry run (/L): nothing is copied or deleted.", OutputKind.Summary));
        HasResult = false;
        FileProgress = 0;
        SelectedTab = 1;
        IsRunning = true;
        StatusText = dryRun ? "Dry run…" : "Running…";
        _stopwatch.Restart();
        _flushTimer.Start();

        int code;
        try
        {
            code = await _runner.RunAsync(args);
        }
        catch (Exception ex)
        {
            _pending.Enqueue(new OutputLine("Could not start robocopy: " + ex.Message, OutputKind.Error));
            code = 16;
        }
        finally
        {
            _stopwatch.Stop();
            _flushTimer.Stop();
            Flush();
            IsRunning = false;
        }

        ResultHeadline = (dryRun ? "Dry run · " : "") + ExitCodes.Headline(code, dryRun) + (code >= 0 ? $" (exit code {code})" : "");
        ResultDetails = string.Join("\n", ExitCodes.Details(code, dryRun));
        ResultFailed = ExitCodes.IsFailure(code);
        HasResult = true;
        StatusText = $"{ResultHeadline}. Took {Elapsed}.";

        if (!dryRun && CurrentFavorite is not null && !IsDirty)
        {
            CurrentFavorite.Model.LastRun = now;
            CurrentFavorite.Model.LastExitCode = code;
            CurrentFavorite.Refresh();
            PersistFavorites();
        }
    }

    private static string? FindLogPath(JobSettings s, DateTime now)
    {
        foreach (var id in new[] { "LOG", "LOGAPPEND", "UNILOG" })
            if (s.Options.TryGetValue(id, out var p) && !string.IsNullOrWhiteSpace(p))
                return CommandBuilder.Expand(p.Trim().Trim('"'), now);
        return null;
    }

    private void Flush()
    {
        var pct = Interlocked.Exchange(ref _pendingProgress, -1);
        if (pct >= 0)
            FileProgress = pct;
        Elapsed = _stopwatch.Elapsed.ToString(_stopwatch.Elapsed.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss");

        int n = 0;
        while (n < 5000 && _pending.TryDequeue(out var line))
        {
            n++;
            if (Output.Count >= MaxOutputLines)
            {
                if (!_outputTruncated)
                {
                    Output.Add(new OutputLine("… more output is not shown here. Use a log file (/LOG) to keep all of it.", OutputKind.Error));
                    _outputTruncated = true;
                }
                continue;
            }
            Output.Add(line);
        }
    }

    private static OutputKind Classify(string line)
    {
        if (line.Contains("ERROR", StringComparison.Ordinal) || line.Contains("FEJL", StringComparison.Ordinal))
            return OutputKind.Error;
        if (line.Contains("*EXTRA", StringComparison.Ordinal))
            return OutputKind.Extra;
        var t = line.TrimStart();
        if (t.StartsWith("Dirs :") || t.StartsWith("Files :") || t.StartsWith("Bytes :") || t.StartsWith("Times :") ||
            t.StartsWith("Speed :") || t.StartsWith("Ended :"))
            return OutputKind.Summary;
        return OutputKind.Normal;
    }

    // ───────────────────────── Session ─────────────────────────

    public void SaveState(double width, double height, bool maximized)
    {
        try
        {
            _store.SaveState(new AppState
            {
                LastSettings = BuildSettings(),
                LastFavoriteId = CurrentFavorite?.Model.Id,
                WindowWidth = width,
                WindowHeight = height,
                WindowMaximized = maximized,
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not worth bothering the user about on exit.
        }
    }

    public AppState LoadWindowState() => _store.LoadState();

    public void StopIfRunning() => _runner.Stop();

    public bool IsJobRunning => _runner.IsRunning;

    private static string CategoryIcon(string category) => category switch
    {
        OptionCatalog.ModeCategory => "",
        OptionCatalog.SelectionCategory => "",
        OptionCatalog.AttributesCategory => "",
        OptionCatalog.ReliabilityCategory => "",
        OptionCatalog.LoggingCategory => "",
        OptionCatalog.SchedulingCategory => "",
        _ => "",
    };
}
