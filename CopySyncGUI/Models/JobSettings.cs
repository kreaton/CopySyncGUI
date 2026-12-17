namespace CopySyncGUI.Models;

/// <summary>
/// Everything needed to rebuild a robocopy command and the UI that edits it. This is what a
/// favorite stores, so the UI comes back exactly as it was saved.
/// </summary>
public sealed class JobSettings
{
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";

    /// <summary>File name filters after the folders, e.g. *.jpg. Empty means all files (*.*).</summary>
    public List<string> FileFilters { get; set; } = [];

    /// <summary>
    /// The options that are switched on, by <see cref="OptionDefinition.Id"/>. The value is the
    /// number or text for valued options, the choice token for choices, and "" for flags.
    /// List values are separated by newlines.
    /// </summary>
    public Dictionary<string, string> Options
    {
        get => _options;
        // JSON loading hands over a dictionary with the default comparer; keep lookups case-insensitive.
        set => _options = new Dictionary<string, string>(value ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
    }

    private Dictionary<string, string> _options = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Anything the app doesn't know, added to the end of the command as written.</summary>
    public string ExtraArguments { get; set; } = "";

    public JobSettings Clone() => new()
    {
        Source = Source,
        Destination = Destination,
        FileFilters = [.. FileFilters],
        Options = new Dictionary<string, string>(Options, StringComparer.OrdinalIgnoreCase),
        ExtraArguments = ExtraArguments,
    };
}

/// <summary>A saved, named job.</summary>
public sealed class Favorite
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public JobSettings Settings { get; set; } = new();
    public DateTime Created { get; set; } = DateTime.Now;
    public DateTime? LastRun { get; set; }
    public int? LastExitCode { get; set; }
}
