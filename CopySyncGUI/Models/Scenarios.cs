using CopySyncGUI.Services;

namespace CopySyncGUI.Models;

/// <summary>A built-in starting point. Applying one sets the options and keeps the folders you chose.</summary>
public sealed class Scenario
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Options { get; init; }

    /// <summary>Set only when the scenario needs a particular source, such as the empty folder for a fast delete.</summary>
    public string? Source { get; init; }

    public string Icon { get; init; } = "";

    public JobSettings CreateSettings(string currentSource, string currentDestination)
    {
        var parsed = CommandParser.Parse($"robocopy src dst {Options}");
        parsed.Source = Source ?? currentSource;
        parsed.Destination = currentDestination;
        return parsed;
    }
}

public static class Scenarios
{
    /// <summary>An always-empty folder used as the source of a fast delete.</summary>
    public const string EmptyFolder = @"%TEMP%\CopySyncGUI_empty";

    public static IReadOnlyList<Scenario> All { get; } =
    [
        new()
        {
            Name = "Backup mirror",
            Icon = "",
            Description =
                "Keep an exact copy of a folder on another drive, like Sync-Directories.ps1. Files you deleted in the " +
                "source are deleted in the backup too. Hidden files are skipped, and times are compared with 2 seconds' " +
                "slack for USB and NAS drives.",
            Options = "/MIR /FFT /Z /XA:H /R:3 /W:5 /MT /NP",
        },
        new()
        {
            Name = "Developer backup",
            Icon = "",
            Description =
                "Mirror a source-code folder but leave out build output and caches: bin, obj, .vs and node_modules. " +
                "Much smaller and faster than copying everything.",
            Options = "/MIR /XD bin obj .vs node_modules packages TestResults /XF *.user /FFT /R:3 /W:5 /MT:16 /NP",
        },
        new()
        {
            Name = "Move to another drive",
            Icon = "",
            Description =
                "Move a folder and everything in it, like Move-Directories.ps1: each file is copied, then deleted from " +
                "the source. Files with the same name in the destination are overwritten; nothing in the destination is deleted.",
            Options = "/E /MOVE /FFT /R:3 /W:5 /MT /NP",
        },
        new()
        {
            Name = "Add new files only",
            Icon = "",
            Description =
                "Copy what is new or changed, but never overwrite a newer file in the destination, and never delete " +
                "anything. Safe for folders that are edited on both sides.",
            Options = "/E /XO /FFT /R:3 /W:5",
        },
        new()
        {
            Name = "Many small files to USB",
            Icon = "",
            Description =
                "Fast copy of a huge number of small files, for example to a USB stick. File and folder lists are " +
                "turned off, because printing them costs real time, and only a few threads are used, since cheap USB " +
                "sticks get slower with many parallel writes.",
            Options = "/E /FFT /MT:4 /R:1 /W:1 /NFL /NDL /NP",
        },
        new()
        {
            Name = "Big files over the network",
            Icon = "",
            Description =
                "Copy large files such as videos or disk images to a NAS or a share. Restartable mode lets a file " +
                "resume after a network drop, and you see the estimated time per file.",
            Options = "/E /Z /FFT /R:5 /W:10 /ETA",
        },
        new()
        {
            Name = "Archive old files",
            Icon = "",
            Description =
                "Move files that haven't changed for a year to an archive drive, keeping the folder structure. " +
                "Change the number of days under Which files → Only old files.",
            Options = "/E /MOVE /MINAGE:365 /FFT /R:3 /W:5 /NP",
        },
        new()
        {
            Name = "Copy with permissions",
            Icon = "",
            Description =
                "Copy between NTFS drives and keep permissions, owner and folder dates, for example when moving data " +
                "to a new disk. Run the app as administrator for this.",
            Options = "/E /COPYALL /DCOPY:DAT /B /R:3 /W:5 /MT /NP",
        },
        new()
        {
            Name = "Fast delete (purge)",
            Icon = "",
            Source = EmptyFolder,
            Description =
                "Empty a huge folder much faster than Explorer by mirroring an empty folder over it. Pick the folder to " +
                "empty as the destination. Everything in it is deleted permanently, not moved to the Recycle Bin. The " +
                "folder itself stays, empty.",
            Options = "/MIR /R:1 /W:1 /NFL /NDL /NJH /NP",
        },
        new()
        {
            Name = "Folder structure only",
            Icon = "",
            Description =
                "Copy the folders without any files, for example to set up the same structure on a new drive. " +
                "/XF * excludes every file.",
            Options = "/E /XF * /R:1 /W:1",
        },
    ];
}
