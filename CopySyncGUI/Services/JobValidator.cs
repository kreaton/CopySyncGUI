using CopySyncGUI.Models;

namespace CopySyncGUI.Services;

public enum IssueLevel { Info, Warning, Danger, Error }

/// <summary>A note about the current job, shown under the command preview.</summary>
public sealed record JobIssue(IssueLevel Level, string Text)
{
    public string Icon => Level switch
    {
        IssueLevel.Error => "",
        IssueLevel.Danger => "",
        IssueLevel.Warning => "",
        _ => "",
    };
}

/// <summary>Finds mistakes and risks in a job before it is run.</summary>
public static class JobValidator
{
    public static List<JobIssue> Check(JobSettings s)
    {
        var issues = new List<JobIssue>();
        bool Has(string id) => s.Options.ContainsKey(id);
        string Val(string id) => s.Options.GetValueOrDefault(id) ?? "";
        var mode = Val("MODE");

        if (string.IsNullOrWhiteSpace(s.Source))
            issues.Add(new(IssueLevel.Error, "Choose a source folder: the folder to copy from."));
        if (string.IsNullOrWhiteSpace(s.Destination))
            issues.Add(new(IssueLevel.Error, "Choose a destination folder: the folder to copy to."));

        if (!string.IsNullOrWhiteSpace(s.Source) && !string.IsNullOrWhiteSpace(s.Destination))
        {
            var src = Full(s.Source);
            var dst = Full(s.Destination);
            if (src is not null && dst is not null)
            {
                if (src.Equals(dst, StringComparison.OrdinalIgnoreCase))
                    issues.Add(new(IssueLevel.Error, "Source and destination are the same folder."));
                else if (dst.StartsWith(src + "\\", StringComparison.OrdinalIgnoreCase))
                    issues.Add(new(IssueLevel.Warning, "The destination is inside the source. Exclude it with /XD, or robocopy will copy the copy."));
                else if (src.StartsWith(dst + "\\", StringComparison.OrdinalIgnoreCase) && (mode == "/MIR" || Has("PURGE")))
                    issues.Add(new(IssueLevel.Error, "The source is inside the destination. Mirroring or purging would delete the destination's other content, and possibly the source."));
            }
        }

        if (mode == "/MIR")
            issues.Add(new(IssueLevel.Danger, Has("XX")
                ? "Mirror with /XX: the destination is updated, but extra files there are kept."
                : "Mirror deletes files and folders in the destination that are not in the source. Try a dry run first."));
        if (Has("PURGE") && mode != "/MIR")
            issues.Add(new(IssueLevel.Danger, "/PURGE deletes files and folders in the destination that are not in the source."));
        if (mode is "/MOVE" or "/MOV")
            issues.Add(new(IssueLevel.Danger, "Move deletes the files from the source after copying them."));
        if (s.Source.Contains("CopySyncGUI_empty", StringComparison.OrdinalIgnoreCase) && (mode == "/MIR" || Has("PURGE")))
            issues.Add(new(IssueLevel.Danger, "Fast delete: everything in the destination folder is deleted permanently, not moved to the Recycle Bin."));

        if (mode == "/MIR" && Has("SUBDIRS"))
            issues.Add(new(IssueLevel.Info, "Mirror already includes all subfolders; the Subfolders choice is not needed."));
        if (mode is "/MOVE" or "/MOV" or "" && !Has("SUBDIRS") && !Has("LEV"))
            issues.Add(new(IssueLevel.Info, "Only files in the top folder are included. Choose Subfolders → All subfolders (/E) to include the rest."));

        if (!Has("R"))
            issues.Add(new(IssueLevel.Warning, "No retry limit: robocopy retries a failed file 1,000,000 times, 30 seconds apart. Set /R:3 /W:5 under Speed and retries."));
        if (Has("MT") && Has("IPG"))
            issues.Add(new(IssueLevel.Error, "/MT and /IPG can't be used together."));
        if (Has("XO") && Has("XN"))
            issues.Add(new(IssueLevel.Warning, "/XO and /XN together skip every file that differs in time."));
        if (Has("A") && Has("M"))
            issues.Add(new(IssueLevel.Warning, "/A and /M do almost the same; use one of them."));
        if (new[] { "LOG", "LOGAPPEND", "UNILOG" }.Count(Has) > 1)
            issues.Add(new(IssueLevel.Warning, "More than one log file option is on. Robocopy uses only one."));
        if ((Has("LOG") || Has("LOGAPPEND") || Has("UNILOG")) && !Has("TEE"))
            issues.Add(new(IssueLevel.Info, "The output goes to the log file only. Turn on /TEE to see it here too."));
        if (Has("MON") || Has("MOT"))
            issues.Add(new(IssueLevel.Warning, "With /MON or /MOT robocopy keeps running and watching for changes until you press Stop."));
        if (Has("COPYALL") || Has("B") || Has("ZB") || Val("COPY").Contains('O', StringComparison.OrdinalIgnoreCase) || Val("COPY").Contains('U', StringComparison.OrdinalIgnoreCase))
            issues.Add(new(IssueLevel.Info, "Copying owner or auditing info, and backup mode, need the app to run as administrator."));
        if (Has("L"))
            issues.Add(new(IssueLevel.Info, "/L is on: every run is a dry run and nothing is changed."));

        foreach (var def in OptionCatalog.All)
        {
            if (def.Kind is OptionKind.Number or OptionKind.Text or OptionKind.List &&
                s.Options.TryGetValue(def.Id, out var v) && string.IsNullOrWhiteSpace(v))
                issues.Add(new(IssueLevel.Warning, $"{def.Title} ({def.Switch}) is on but has no value, so it is left out."));
            if (def.Kind is OptionKind.Number or OptionKind.OptionalNumber &&
                s.Options.TryGetValue(def.Id, out var n) && n.Trim().Length > 0 && !long.TryParse(n.Trim(), out _))
                issues.Add(new(IssueLevel.Error, $"{def.Title} ({def.Switch}) needs a whole number, not \"{n.Trim()}\"."));
        }

        return issues;
    }

    private static string? Full(string path)
    {
        try
        {
            path = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
            return Path.GetFullPath(path).TrimEnd('\\');
        }
        catch
        {
            return null;
        }
    }
}
