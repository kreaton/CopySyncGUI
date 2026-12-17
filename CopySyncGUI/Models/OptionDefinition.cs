namespace CopySyncGUI.Models;

/// <summary>How an option is written on the robocopy command line and edited in the UI.</summary>
public enum OptionKind
{
    /// <summary>A switch on its own, e.g. <c>/XO</c>.</summary>
    Flag,

    /// <summary>A switch with a required number, e.g. <c>/R:3</c>.</summary>
    Number,

    /// <summary>A switch whose number may be left out, e.g. <c>/MT</c> or <c>/MT:16</c>.</summary>
    OptionalNumber,

    /// <summary>A switch with a text value after a colon, e.g. <c>/COPY:DAT</c> or <c>/LOG:file</c>.</summary>
    Text,

    /// <summary>A switch followed by one or more separate values, e.g. <c>/XF *.tmp *.bak</c>.</summary>
    List,

    /// <summary>A group of switches where at most one can be used, e.g. <c>/S</c> or <c>/E</c>.</summary>
    Choice,
}

/// <summary>How careful the user should be with an option. Shown as a coloured badge.</summary>
public enum OptionRisk
{
    None,
    /// <summary>Changes a lot, or can be slow or surprising.</summary>
    Caution,
    /// <summary>Deletes or removes files.</summary>
    Destructive,
}

/// <summary>One entry of a <see cref="OptionKind.Choice"/> option.</summary>
/// <param name="Token">What goes on the command line; empty means "none of these".</param>
/// <param name="Label">Short name shown in the drop-down.</param>
/// <param name="Explanation">One or two sentences about what this choice does.</param>
public sealed record ChoiceItem(string Token, string Label, string Explanation)
{
    public override string ToString() => Label;
}

/// <summary>
/// Describes one robocopy option: how to write it, and how to explain it to someone who
/// has never read <c>robocopy /?</c>.
/// </summary>
public sealed class OptionDefinition
{
    /// <summary>Stable key used in saved favorites. Never change it once shipped.</summary>
    public required string Id { get; init; }

    /// <summary>The switch without a value, e.g. <c>/MT</c>. Empty for <see cref="OptionKind.Choice"/>.</summary>
    public string Switch { get; init; } = "";

    public required OptionKind Kind { get; init; }
    public required string Category { get; init; }

    /// <summary>A few words, e.g. "Skip older files".</summary>
    public required string Title { get; init; }

    /// <summary>One line shown under the title in the list.</summary>
    public required string Summary { get; init; }

    /// <summary>The full explanation shown in the help panel.</summary>
    public required string Details { get; init; }

    /// <summary>An example of when you would use it.</summary>
    public string? Example { get; init; }

    public OptionRisk Risk { get; init; }

    /// <summary>Value put in the editor when the option is switched on.</summary>
    public string? DefaultValue { get; init; }

    /// <summary>Suggestions offered in an editable drop-down for <see cref="OptionKind.Text"/>.</summary>
    public IReadOnlyList<string> Suggestions { get; init; } = [];

    /// <summary>The entries of a <see cref="OptionKind.Choice"/> option. The first one should be the "none" entry.</summary>
    public IReadOnlyList<ChoiceItem> Choices { get; init; } = [];

    /// <summary>Hint shown in an empty value box.</summary>
    public string? Placeholder { get; init; }

    /// <summary>True when the text value is a file path that can be picked with a dialog.</summary>
    public bool IsFilePath { get; init; }

    /// <summary>What robocopy does when the option is not given, if worth saying.</summary>
    public string? WhenOff { get; init; }

    /// <summary>Switch text shown in the badge, e.g. "/MT[:n]" or "/S · /E".</summary>
    public string DisplaySwitch => Kind switch
    {
        OptionKind.Flag => Switch,
        OptionKind.Number => Switch + ":n",
        OptionKind.OptionalNumber => Switch + "[:n]",
        OptionKind.Text => Switch + ":…",
        OptionKind.List => Switch + " …",
        OptionKind.Choice => string.Join(" · ", Choices.Where(c => c.Token.Length > 0).Select(c => c.Token)),
        _ => Switch,
    };

    public bool HasValue => Kind is OptionKind.Number or OptionKind.OptionalNumber or OptionKind.Text or OptionKind.List;
}
