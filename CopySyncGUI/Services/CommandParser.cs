using System.Text;
using CopySyncGUI.Models;

namespace CopySyncGUI.Services;

/// <summary>
/// Reads a robocopy command (pasted from a script, a .bat file or a blog post) back into
/// <see cref="JobSettings"/>, so it can be edited in the UI and saved as a favorite.
/// </summary>
public static class CommandParser
{
    public static JobSettings Parse(string commandLine)
    {
        var tokens = Tokenize(commandLine.Replace("\r", " ").Replace("\n", " ").Replace("^ ", " ")).ToList();

        // Drop a leading "robocopy", "robocopy.exe", "& robocopy" or a full path to it.
        int start = 0;
        if (start < tokens.Count && tokens[start] == "&")
            start++;
        if (start < tokens.Count &&
            Path.GetFileNameWithoutExtension(tokens[start]).Equals("robocopy", StringComparison.OrdinalIgnoreCase))
            start++;

        var settings = new JobSettings();
        var extra = new List<string>();
        int positional = 0;

        for (int i = start; i < tokens.Count; i++)
        {
            var token = tokens[i];

            if (!IsSwitch(token))
            {
                switch (positional++)
                {
                    case 0: settings.Source = token; break;
                    case 1: settings.Destination = token; break;
                    default: settings.FileFilters.Add(token); break;
                }
                continue;
            }

            if (!TryMatch(token, out var def, out var value))
            {
                extra.Add(CommandBuilder.Quote(token));
                continue;
            }

            if (def.Kind == OptionKind.List)
            {
                // Values follow as separate tokens until the next switch.
                var items = new List<string>();
                if (value.Length > 0)
                    items.Add(value);
                while (i + 1 < tokens.Count && !IsSwitch(tokens[i + 1]))
                    items.Add(tokens[++i]);
                if (settings.Options.TryGetValue(def.Id, out var existing) && existing.Length > 0)
                    items.InsertRange(0, CommandBuilder.SplitList(existing));
                settings.Options[def.Id] = string.Join('\n', items);
            }
            else
            {
                settings.Options[def.Id] = value;
            }
        }

        settings.ExtraArguments = string.Join(' ', extra);
        return settings;
    }

    private static bool IsSwitch(string token) => token.Length > 1 && token[0] == '/' && !token.StartsWith("//");

    /// <summary>Finds the option a switch belongs to, and the value written after it.</summary>
    internal static bool TryMatch(string token, out OptionDefinition def, out string value)
    {
        foreach (var d in OptionCatalog.All)
        {
            if (d.Kind == OptionKind.Choice)
            {
                var choice = d.Choices.FirstOrDefault(c => c.Token.Length > 0 &&
                                                           c.Token.Equals(token, StringComparison.OrdinalIgnoreCase));
                if (choice is not null)
                {
                    def = d;
                    value = choice.Token;
                    return true;
                }
                continue;
            }

            if (token.Equals(d.Switch, StringComparison.OrdinalIgnoreCase) &&
                d.Kind is OptionKind.Flag or OptionKind.OptionalNumber or OptionKind.List)
            {
                def = d;
                value = "";
                return true;
            }

            if (d.Kind != OptionKind.Flag && token.StartsWith(d.Switch + ":", StringComparison.OrdinalIgnoreCase))
            {
                def = d;
                value = token[(d.Switch.Length + 1)..];
                return true;
            }
        }

        def = null!;
        value = "";
        return false;
    }

    /// <summary>Splits a command line on spaces, keeping "quoted parts" together (quotes removed).</summary>
    internal static IEnumerable<string> Tokenize(string commandLine)
    {
        var sb = new StringBuilder();
        bool inQuotes = false, any = false;

        foreach (char c in commandLine)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                any = true;
            }
            else if (!inQuotes && char.IsWhiteSpace(c))
            {
                if (any || sb.Length > 0)
                    yield return sb.ToString();
                sb.Clear();
                any = false;
            }
            else
            {
                sb.Append(c);
            }
        }
        if (any || sb.Length > 0)
            yield return sb.ToString();
    }
}
