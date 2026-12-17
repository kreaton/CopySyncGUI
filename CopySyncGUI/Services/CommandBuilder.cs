using System.Text;
using CopySyncGUI.Models;

namespace CopySyncGUI.Services;

/// <summary>Turns <see cref="JobSettings"/> into the robocopy argument string.</summary>
public static class CommandBuilder
{
    public const string DatePlaceholder = "{date}";

    /// <summary>Builds the arguments (without "robocopy" in front).</summary>
    /// <param name="dryRun">Adds /L if it isn't there already.</param>
    /// <param name="now">Time used for {date} in log paths; null leaves {date} and %VARS% as written.</param>
    public static string BuildArguments(JobSettings settings, bool dryRun = false, DateTime? now = null)
    {
        var parts = new List<string>
        {
            Quote(NormalizeFolder(Expand(settings.Source, now))),
            Quote(NormalizeFolder(Expand(settings.Destination, now))),
        };
        parts.AddRange(settings.FileFilters.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => Quote(f.Trim())));

        bool hasL = false;
        foreach (var def in OptionCatalog.All)
        {
            if (!settings.Options.TryGetValue(def.Id, out var value))
                continue;
            if (def.Id == "L")
                hasL = true;
            parts.AddRange(Format(def, value ?? "", now));
        }

        if (dryRun && !hasL)
            parts.Add("/L");

        var extra = settings.ExtraArguments?.Trim();
        if (!string.IsNullOrEmpty(extra))
            parts.Add(extra);

        return string.Join(' ', parts.Where(p => p.Length > 0));
    }

    public static string BuildCommandLine(JobSettings settings, bool dryRun = false, DateTime? now = null) =>
        "robocopy " + BuildArguments(settings, dryRun, now);

    /// <summary>The command-line pieces for one option, or nothing if it has no valid value.</summary>
    public static IEnumerable<string> Format(OptionDefinition def, string value, DateTime? now = null)
    {
        value = value.Trim();
        switch (def.Kind)
        {
            case OptionKind.Flag:
                yield return def.Switch;
                break;

            case OptionKind.Number:
                if (value.Length > 0)
                    yield return $"{def.Switch}:{value}";
                break;

            case OptionKind.OptionalNumber:
                yield return value.Length > 0 ? $"{def.Switch}:{value}" : def.Switch;
                break;

            case OptionKind.Text:
                if (value.Length > 0)
                {
                    var text = def.IsFilePath ? Expand(value, now) : value;
                    yield return Quote($"{def.Switch}:{text}");
                }
                break;

            case OptionKind.List:
                var items = SplitList(value).ToList();
                if (items.Count > 0)
                {
                    yield return def.Switch;
                    foreach (var item in items)
                        yield return Quote(item);
                }
                break;

            case OptionKind.Choice:
                if (value.Length > 0)
                    yield return value;
                break;
        }
    }

    public static IEnumerable<string> SplitList(string value) =>
        value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .Where(s => s.Length > 0);

    /// <summary>Replaces {date} and %ENVIRONMENT% variables, when a time is given.</summary>
    public static string Expand(string value, DateTime? now)
    {
        if (now is null || string.IsNullOrEmpty(value))
            return value;
        value = value.Replace(DatePlaceholder, now.Value.ToString("yyyy-MM-dd_HH-mm-ss"), StringComparison.OrdinalIgnoreCase);
        return Environment.ExpandEnvironmentVariables(value);
    }

    /// <summary>
    /// Removes a trailing backslash, except for drive roots. Robocopy reads <c>"C:\My Folder\"</c>
    /// as an escaped quote, which breaks the whole command.
    /// </summary>
    public static string NormalizeFolder(string path)
    {
        path = path.Trim().Trim('"');
        while (path.Length > 3 && (path.EndsWith('\\') || path.EndsWith('/')))
            path = path[..^1];
        return path;
    }

    /// <summary>Quotes an argument when it has spaces or characters the shell would act on.</summary>
    public static string Quote(string arg)
    {
        if (arg.Length == 0)
            return "\"\"";
        if (arg.IndexOfAny([' ', '\t', '&', '|', '<', '>', '^', '(', ')', ',', ';', '=']) < 0)
            return arg;

        var sb = new StringBuilder("\"");
        sb.Append(arg);
        // A backslash right before the closing quote would escape it.
        if (arg.EndsWith('\\'))
            sb.Append('\\');
        sb.Append('"');
        return sb.ToString();
    }

}
