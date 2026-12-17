namespace CopySyncGUI.Services;

/// <summary>Explains robocopy's exit code, which is a set of bit flags rather than a plain error number.</summary>
public static class ExitCodes
{
    public static bool IsFailure(int code) => code >= 8 || code < 0;

    public static string Headline(int code, bool dryRun = false) => dryRun ? DryRunHeadline(code) : code switch
    {
        < 0 => "Stopped",
        0 => "Nothing to do: everything was already up to date",
        1 => "Done: files were copied",
        >= 16 => "Fatal error: robocopy did not copy anything",
        >= 8 => "Done with errors: some files could not be copied",
        _ => (code & 1) != 0 ? "Done: files were copied, with notes" : "Done, with notes",
    };

    private static string DryRunHeadline(int code) => code switch
    {
        < 0 => "Stopped",
        0 => "Nothing would change: everything is already up to date",
        >= 16 => "Fatal error: the job could not run",
        >= 8 => "Some files or folders could not be read",
        _ => (code & 1) != 0 ? "Files would be copied" : "No files would be copied",
    };

    /// <summary>One line per flag that is set.</summary>
    public static IReadOnlyList<string> Details(int code, bool dryRun = false)
    {
        if (dryRun && code >= 0)
            return Details(code).Select(l => l
                .Replace("were copied", "would be copied")
                .Replace("/MIR or /PURGE would delete them", "/MIR or /PURGE deletes them")).ToList();
        var lines = new List<string>();
        if (code < 0)
        {
            lines.Add("The job was stopped before robocopy finished.");
            return lines;
        }
        if (code == 0)
            lines.Add("0: no files were copied and no differences were found.");
        if ((code & 1) != 0)
            lines.Add("1: one or more files were copied.");
        if ((code & 2) != 0)
            lines.Add("2: extra files or folders exist in the destination (not in the source). /MIR or /PURGE would delete them.");
        if ((code & 4) != 0)
            lines.Add("4: mismatched files or folders were found (a file in one place is a folder in the other). See the log.");
        if ((code & 8) != 0)
            lines.Add("8: some files or folders could not be copied, even after retries. Look for ERROR lines in the output.");
        if ((code & 16) != 0)
            lines.Add("16: serious error. Robocopy did not copy anything: check the paths, your permissions and the options.");
        return lines;
    }

    public const string Overview =
        "Robocopy's exit code is a sum of flags: 1 = files copied, 2 = extra files in destination, " +
        "4 = mismatches, 8 = some copies failed, 16 = fatal error. Codes 0 to 7 mean success; 8 and above mean something went wrong.";
}
