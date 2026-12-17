namespace CopySyncGUI.Models;

/// <summary>
/// Every robocopy option the app knows, grouped in categories, each with a plain-language
/// explanation. The order here is the order in the UI.
/// </summary>
public static class OptionCatalog
{
    public const string ModeCategory = "Mode and folders";
    public const string SelectionCategory = "Which files";
    public const string AttributesCategory = "What is copied";
    public const string ReliabilityCategory = "Speed and retries";
    public const string LoggingCategory = "Logging and output";
    public const string SchedulingCategory = "Scheduling";

    public static IReadOnlyList<string> Categories { get; } =
    [
        ModeCategory, SelectionCategory, AttributesCategory, ReliabilityCategory, LoggingCategory, SchedulingCategory,
    ];

    /// <summary>Short description of each category, shown above its options.</summary>
    public static IReadOnlyDictionary<string, string> CategoryDescriptions { get; } = new Dictionary<string, string>
    {
        [ModeCategory] = "The big decisions: copy, mirror or move, and whether subfolders are included.",
        [SelectionCategory] = "Filters that decide which files and folders robocopy looks at or skips.",
        [AttributesCategory] = "Which parts of a file travel with it: data, timestamps, attributes, permissions, owner.",
        [ReliabilityCategory] = "Threads, retries and modes that help on slow, flaky or locked storage.",
        [LoggingCategory] = "What robocopy prints, where the log goes, and the dry-run switch.",
        [SchedulingCategory] = "Keep watching for changes, or only run in certain hours.",
    };

    public static IReadOnlyList<OptionDefinition> All { get; } = Build();

    private static readonly Dictionary<string, OptionDefinition> s_byId =
        All.ToDictionary(o => o.Id, StringComparer.OrdinalIgnoreCase);

    public static OptionDefinition? Find(string id) => s_byId.GetValueOrDefault(id);

    private static List<OptionDefinition> Build() =>
    [
        // ───────────────────────── Mode and folders ─────────────────────────
        new()
        {
            Id = "MODE", Kind = OptionKind.Choice, Category = ModeCategory,
            Title = "Copy, mirror or move",
            Summary = "Plain copy, an exact mirror that deletes extras, or a move that removes the source.",
            Details =
                "This is the most important choice, because two of the four modes delete files.\n\n" +
                "• Copy (no switch) adds new and changed files to the destination. Nothing is ever deleted.\n" +
                "• Mirror (/MIR) makes the destination an exact copy of the source. It includes all subfolders " +
                "(like /E) and also DELETES files and folders in the destination that no longer exist in the source " +
                "(like /PURGE).\n" +
                "• Move files and folders (/MOVE) copies everything and then deletes it from the source.\n" +
                "• Move files only (/MOV) deletes the copied files from the source but leaves the folders behind.\n\n" +
                "Check the order of source and destination before you mirror. A swapped pair mirrors the old copy over " +
                "the new one and deletes your newer files.",
            Example = "Backup of a projects folder to a USB drive: Mirror. Freeing up a disk: Move files and folders.",
            Risk = OptionRisk.Destructive,
            Choices =
            [
                new("", "Copy", "Copy new and changed files. Nothing is deleted anywhere."),
                new("/MIR", "Mirror (/MIR)", "Exact copy: includes subfolders and deletes destination files that are gone from the source."),
                new("/MOVE", "Move files and folders (/MOVE)", "Copy, then delete the files and folders from the source."),
                new("/MOV", "Move files only (/MOV)", "Copy, then delete the files from the source. Empty folders stay behind."),
            ],
        },
        new()
        {
            Id = "SUBDIRS", Kind = OptionKind.Choice, Category = ModeCategory,
            Title = "Subfolders",
            Summary = "Only the top folder, subfolders that contain files (/S), or all subfolders (/E).",
            Details =
                "By default robocopy copies only the files directly in the source folder.\n\n" +
                "• /S copies subfolders too, but skips folders that are empty.\n" +
                "• /E copies all subfolders, empty ones included. This is usually what you want.\n\n" +
                "Mirror (/MIR) already includes /E, so you don't need to pick it there.",
            Example = "Copying a whole photo library with its year and month folders: /E.",
            WhenOff = "Only the files in the top folder are copied.",
            Choices =
            [
                new("", "Top folder only", "Only the files directly in the source folder."),
                new("/S", "Subfolders, not empty ones (/S)", "Include subfolders, except those that are empty."),
                new("/E", "All subfolders (/E)", "Include every subfolder, empty ones too."),
            ],
        },
        new()
        {
            Id = "LEV", Switch = "/LEV", Kind = OptionKind.Number, Category = ModeCategory,
            Title = "Limit folder depth",
            Summary = "Only go this many levels deep. 1 is the source folder itself.",
            Details =
                "Copies only the top n levels of the folder tree. /LEV:1 is the source folder alone, " +
                "/LEV:2 adds its direct subfolders, and so on. Use it together with /S or /E.",
            Example = "/E /LEV:2 copies a folder and its direct subfolders, but nothing deeper.",
            DefaultValue = "2", Placeholder = "levels",
        },
        new()
        {
            Id = "PURGE", Switch = "/PURGE", Kind = OptionKind.Flag, Category = ModeCategory,
            Title = "Delete extras in destination",
            Summary = "Delete files and folders in the destination that are not in the source.",
            Details =
                "Removes everything in the destination that doesn't exist in the source. Unlike /MIR it doesn't " +
                "turn on subfolders by itself: /E /PURGE is the same as /MIR.\n\n" +
                "A known trick: mirroring or purging an EMPTY source folder over a big folder deletes its contents " +
                "much faster than Explorer or Remove-Item, especially on USB drives.",
            Risk = OptionRisk.Destructive,
        },
        new()
        {
            Id = "CREATE", Switch = "/CREATE", Kind = OptionKind.Flag, Category = ModeCategory,
            Title = "Create folders and empty files only",
            Summary = "Build the folder tree with zero-length files, without copying any data.",
            Details =
                "Creates the folder structure and a zero-length placeholder for each file. Useful to test a large job " +
                "or to prepare a structure; a later run without /CREATE fills in the data.",
            Risk = OptionRisk.Caution,
        },

        // ───────────────────────── Which files ─────────────────────────
        new()
        {
            Id = "XF", Switch = "/XF", Kind = OptionKind.List, Category = SelectionCategory,
            Title = "Exclude files",
            Summary = "Skip files matching these names or wildcards. One per line.",
            Details =
                "Files whose name matches any of the entries are skipped. Wildcards work: * for any text, ? for one " +
                "character. You can also give a full path to skip one specific file.\n\nPut one entry on each line.",
            Example = "*.tmp\nThumbs.db\ndesktop.ini",
            DefaultValue = "*.tmp", Placeholder = "*.tmp",
        },
        new()
        {
            Id = "XD", Switch = "/XD", Kind = OptionKind.List, Category = SelectionCategory,
            Title = "Exclude folders",
            Summary = "Skip folders with these names or paths, and everything in them. One per line.",
            Details =
                "Folders whose name matches are skipped with all their contents. Wildcards work. A name like bin " +
                "matches every folder called bin at any depth; a full path matches only that one folder.\n\n" +
                "With /MIR, an excluded folder in the destination is left alone, not deleted.",
            Example = "bin\nobj\nnode_modules\n.vs",
            DefaultValue = "bin\nobj", Placeholder = "node_modules",
        },
        new()
        {
            Id = "XO", Switch = "/XO", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Skip older files",
            Summary = "Don't overwrite a destination file with an older version from the source.",
            Details =
                "If the destination has a file that is newer than the source's, the source file is skipped. Handy when " +
                "both sides are edited and you never want to roll back a newer file.",
            Example = "Syncing a laptop folder to a shared drive where others may have saved newer versions.",
        },
        new()
        {
            Id = "XN", Switch = "/XN", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Skip newer files",
            Summary = "Skip source files that are newer than the destination's copy.",
            Details = "The opposite of /XO: only replace destination files with source files that are older. Rarely needed.",
        },
        new()
        {
            Id = "XC", Switch = "/XC", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Skip changed files",
            Summary = "Skip files that exist in both places with the same time but a different size.",
            Details = "Files with the same timestamp but a different size are considered \"changed\" and skipped.",
        },
        new()
        {
            Id = "XX", Switch = "/XX", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Ignore extra files",
            Summary = "Don't report or delete files that exist only in the destination.",
            Details =
                "\"Extra\" files exist only in the destination. Normally robocopy lists them, and /MIR or /PURGE deletes " +
                "them. With /XX they are ignored: combined with /MIR you get a mirror that never deletes anything.",
            Example = "/MIR /XX keeps the destination up to date without removing files you added there.",
        },
        new()
        {
            Id = "XL", Switch = "/XL", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Only update existing files",
            Summary = "Skip \"lonely\" files: files that exist only in the source.",
            Details = "Only files that already exist in the destination are copied. New files in the source are skipped.",
        },
        new()
        {
            Id = "IS", Switch = "/IS", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Include same files",
            Summary = "Copy files even when they look identical (same size and time).",
            Details =
                "Robocopy normally skips files that have the same size and timestamp in both places. /IS copies them " +
                "anyway, for example to repair a destination you think is damaged.",
            Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "IT", Switch = "/IT", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Include tweaked files",
            Summary = "Copy files whose size and time match but whose attributes differ.",
            Details = "\"Tweaked\" files have the same data and time but different attributes (like read-only or hidden).",
        },
        new()
        {
            Id = "IM", Switch = "/IM", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Include modified files",
            Summary = "Copy files whose change time differs, even if size and write time match.",
            Details = "Includes files where only the change time differs. Available in newer versions of Windows.",
        },
        new()
        {
            Id = "XA", Switch = "/XA", Kind = OptionKind.Text, Category = SelectionCategory,
            Title = "Exclude by attribute",
            Summary = "Skip files that have any of these attributes, e.g. H for hidden.",
            Details =
                "Letters: R read-only, A archive, S system, H hidden, C compressed, N not content indexed, " +
                "E encrypted, T temporary, O offline.\n\n/XA:H skips hidden files, /XA:SH skips system and hidden files. " +
                "Note: this filters files only, not folders.",
            Example = "/XA:SH skips Windows' hidden system files such as desktop.ini and Thumbs.db.",
            DefaultValue = "H", Suggestions = ["H", "S", "SH", "T", "O", "SHT"], Placeholder = "RASHCNETO",
        },
        new()
        {
            Id = "IA", Switch = "/IA", Kind = OptionKind.Text, Category = SelectionCategory,
            Title = "Include only by attribute",
            Summary = "Only copy files that have any of these attributes.",
            Details = "Letters as for /XA: R A S H C N E T O. /IA:A copies only files with the archive attribute set.",
            DefaultValue = "A", Suggestions = ["A", "R", "H", "S"], Placeholder = "RASHCNETO",
        },
        new()
        {
            Id = "A", Switch = "/A", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Only archive-marked files",
            Summary = "Copy only files with the archive attribute, and leave it set.",
            Details =
                "Windows sets the archive attribute when a file changes. /A copies only those files and leaves the " +
                "attribute alone, so the next run copies them again. See /M for an incremental backup.",
        },
        new()
        {
            Id = "M", Switch = "/M", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Only archive-marked, then clear",
            Summary = "Copy only files with the archive attribute, and clear it in the source.",
            Details =
                "Like /A, but robocopy clears the archive attribute in the source after copying. The next run then " +
                "only copies files changed since: a classic incremental backup. It changes the source files' attributes.",
            Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "MAX", Switch = "/MAX", Kind = OptionKind.Number, Category = SelectionCategory,
            Title = "Maximum file size",
            Summary = "Skip files larger than this many bytes.",
            Details = "Files bigger than n bytes are skipped. 104857600 is 100 MB, 1073741824 is 1 GB.",
            DefaultValue = "104857600", Placeholder = "bytes",
        },
        new()
        {
            Id = "MIN", Switch = "/MIN", Kind = OptionKind.Number, Category = SelectionCategory,
            Title = "Minimum file size",
            Summary = "Skip files smaller than this many bytes.",
            Details = "Files smaller than n bytes are skipped. 1048576 is 1 MB.",
            DefaultValue = "1048576", Placeholder = "bytes",
        },
        new()
        {
            Id = "MAXAGE", Switch = "/MAXAGE", Kind = OptionKind.Text, Category = SelectionCategory,
            Title = "Only recent files",
            Summary = "Skip files older than n days, or last changed before a date (YYYYMMDD).",
            Details =
                "A number up to 1899 means days: /MAXAGE:30 copies only files changed in the last 30 days. A larger " +
                "number is a date: /MAXAGE:20260101 copies only files changed on or after 1 January 2026.",
            DefaultValue = "30", Suggestions = ["1", "7", "30", "365"], Placeholder = "days or YYYYMMDD",
        },
        new()
        {
            Id = "MINAGE", Switch = "/MINAGE", Kind = OptionKind.Text, Category = SelectionCategory,
            Title = "Only old files",
            Summary = "Skip files newer than n days, or changed after a date (YYYYMMDD).",
            Details =
                "The opposite of /MAXAGE. /MINAGE:365 copies only files that haven't changed for a year. Good with " +
                "/MOVE for archiving old material.",
            DefaultValue = "365", Suggestions = ["30", "90", "365"], Placeholder = "days or YYYYMMDD",
        },
        new()
        {
            Id = "MAXLAD", Switch = "/MAXLAD", Kind = OptionKind.Text, Category = SelectionCategory,
            Title = "Only recently opened files",
            Summary = "Skip files not opened (accessed) in the last n days or since a date.",
            Details = "Like /MAXAGE, but uses the last access date. Windows often doesn't update access dates, so test first.",
            DefaultValue = "30", Placeholder = "days or YYYYMMDD",
        },
        new()
        {
            Id = "MINLAD", Switch = "/MINLAD", Kind = OptionKind.Text, Category = SelectionCategory,
            Title = "Only long-unopened files",
            Summary = "Skip files opened (accessed) in the last n days or after a date.",
            Details = "Like /MINAGE, but uses the last access date.",
            DefaultValue = "365", Placeholder = "days or YYYYMMDD",
        },
        new()
        {
            Id = "XJ", Switch = "/XJ", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Skip junctions and links",
            Summary = "Don't follow junction points and symbolic links.",
            Details =
                "Junctions are folder links. Following them can copy the same data twice or loop forever; for example " +
                "the old \"Application Data\" junction inside a user profile. Recommended when copying a user profile or a whole drive.",
            Example = "Backing up C:\\Users\\you: use /XJ.",
        },
        new()
        {
            Id = "XJD", Switch = "/XJD", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Skip folder links",
            Summary = "Don't follow symbolic links that point to folders.",
            Details = "Like /XJ, but only for links to folders.",
        },
        new()
        {
            Id = "XJF", Switch = "/XJF", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Skip file links",
            Summary = "Don't follow symbolic links that point to files.",
            Details = "Like /XJ, but only for links to files.",
        },
        new()
        {
            Id = "FFT", Switch = "/FFT", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Allow 2-second time difference",
            Summary = "Treat times within 2 seconds as equal. Use for USB, FAT/exFAT and NAS drives.",
            Details =
                "FAT and exFAT drives (most USB sticks) and many NAS devices store times with 2-second precision. " +
                "Without /FFT robocopy thinks every file changed and copies everything again each time.",
            Example = "Any job where the destination is a USB stick or a NAS.",
        },
        new()
        {
            Id = "DST", Switch = "/DST", Kind = OptionKind.Flag, Category = SelectionCategory,
            Title = "Allow daylight-saving difference",
            Summary = "Treat files that differ by exactly one hour as equal.",
            Details = "Compensates for the one-hour shift some file systems show after a daylight saving time change.",
        },

        // ───────────────────────── What is copied ─────────────────────────
        new()
        {
            Id = "COPY", Switch = "/COPY", Kind = OptionKind.Text, Category = AttributesCategory,
            Title = "File properties to copy",
            Summary = "Which parts of each file to copy. The default is DAT.",
            Details =
                "Letters: D data, A attributes, T timestamps, S security (NTFS permissions), O owner, U auditing, " +
                "X skip alternate data streams.\n\n" +
                "DAT (the default) is right for most copies. DATS also brings permissions, DATSOU is everything, " +
                "which needs admin rights. Copying to a USB or NAS drive that doesn't support permissions: stay with DAT.",
            WhenOff = "DAT: data, attributes and timestamps.",
            DefaultValue = "DAT", Suggestions = ["DAT", "DA", "D", "DATS", "DATSO", "DATSOU"], Placeholder = "DATSOU",
        },
        new()
        {
            Id = "DCOPY", Switch = "/DCOPY", Kind = OptionKind.Text, Category = AttributesCategory,
            Title = "Folder properties to copy",
            Summary = "Which parts of each folder to copy. The default is DA.",
            Details =
                "Letters: D data, A attributes, T timestamps, E extended attributes, X skip alternate data streams.\n\n" +
                "Add T (DAT) to keep the folders' dates; otherwise every copied folder gets today's date.",
            WhenOff = "DA: data and attributes, folder dates are not kept.",
            DefaultValue = "DAT", Suggestions = ["DA", "DAT", "T"], Placeholder = "DAT",
        },
        new()
        {
            Id = "COPYALL", Switch = "/COPYALL", Kind = OptionKind.Flag, Category = AttributesCategory,
            Title = "Copy everything",
            Summary = "Same as /COPY:DATSOU: data, attributes, times, permissions, owner, auditing.",
            Details = "Copies all file information. Usually needs an administrator prompt and an NTFS destination.",
            Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "SEC", Switch = "/SEC", Kind = OptionKind.Flag, Category = AttributesCategory,
            Title = "Copy permissions",
            Summary = "Same as /COPY:DATS: also copies NTFS permissions.",
            Details = "Keeps who may read and write each file. Only useful between NTFS drives on the same domain or PC.",
        },
        new()
        {
            Id = "NOCOPY", Switch = "/NOCOPY", Kind = OptionKind.Flag, Category = AttributesCategory,
            Title = "Copy no file properties",
            Summary = "Copy nothing; used with /PURGE to only delete extras.",
            Details = "Copies no file information at all. With /PURGE it only removes extra destination files.",
            Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "SECFIX", Switch = "/SECFIX", Kind = OptionKind.Flag, Category = AttributesCategory,
            Title = "Fix permissions on all files",
            Summary = "Update permissions also on files that were skipped as identical.",
            Details = "Applies the source permissions to every destination file, including files that weren't copied.",
        },
        new()
        {
            Id = "TIMFIX", Switch = "/TIMFIX", Kind = OptionKind.Flag, Category = AttributesCategory,
            Title = "Fix times on all files",
            Summary = "Update timestamps also on files that were skipped as identical.",
            Details = "Sets the source timestamps on every destination file, including files that weren't copied.",
        },
        new()
        {
            Id = "APLUS", Switch = "/A+", Kind = OptionKind.Text, Category = AttributesCategory,
            Title = "Add attributes to copies",
            Summary = "Set these attributes on the copied files, e.g. R for read-only.",
            Details = "Letters: R read-only, A archive, S system, H hidden, C compressed, N not indexed, E encrypted, T temporary.",
            DefaultValue = "R", Suggestions = ["R", "A", "H"], Placeholder = "RASHCNET",
        },
        new()
        {
            Id = "AMINUS", Switch = "/A-", Kind = OptionKind.Text, Category = AttributesCategory,
            Title = "Remove attributes from copies",
            Summary = "Clear these attributes on the copied files, e.g. RH.",
            Details = "Letters as for /A+. /A-:SH makes copied hidden system files visible.",
            DefaultValue = "SH", Suggestions = ["R", "H", "SH", "RSH"], Placeholder = "RASHCNET",
        },

        // ───────────────────────── Speed and retries ─────────────────────────
        new()
        {
            Id = "MT", Switch = "/MT", Kind = OptionKind.OptionalNumber, Category = ReliabilityCategory,
            Title = "Multi-threaded copy",
            Summary = "Copy several files at once. 8 threads if empty, up to 128.",
            Details =
                "Copies many files in parallel, which is much faster for lots of small files on SSDs and networks. " +
                "Leave the number empty for 8 threads.\n\n" +
                "On cheap USB sticks or a single spinning disk, many threads can make it slower: try 2 to 4 there. " +
                "Multi-threaded output is jumbled, so write a log file (/LOG) and consider /NP. It can't be combined with /IPG.",
            Example = "/MT:16 for a big folder of source code to a fast SSD.",
            DefaultValue = "", Placeholder = "8",
        },
        new()
        {
            Id = "R", Switch = "/R", Kind = OptionKind.Number, Category = ReliabilityCategory,
            Title = "Retries on failure",
            Summary = "How many times to retry a file that fails. The default is 1 million!",
            Details =
                "When a file can't be copied (locked, network glitch), robocopy waits and tries again. The default is " +
                "1,000,000 retries with 30 seconds between them, so a single locked file can stall a job for weeks. " +
                "Set something small like 3, together with /W.",
            WhenOff = "1,000,000 retries.",
            DefaultValue = "3", Placeholder = "3",
        },
        new()
        {
            Id = "W", Switch = "/W", Kind = OptionKind.Number, Category = ReliabilityCategory,
            Title = "Wait between retries",
            Summary = "Seconds to wait before retrying a failed file. The default is 30.",
            Details = "Used with /R. 5 seconds is plenty for most local and USB jobs.",
            WhenOff = "30 seconds.",
            DefaultValue = "5", Placeholder = "seconds",
        },
        new()
        {
            Id = "REG", Switch = "/REG", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Save /R and /W as default",
            Summary = "Store the /R and /W values in the registry as your new defaults.",
            Details = "Writes the given /R and /W to the registry so robocopy uses them when they're left out later.",
            Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "TBD", Switch = "/TBD", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Wait for share names",
            Summary = "Wait and retry when a network share isn't defined yet (error 67).",
            Details = "Useful in scripts that run right after logon or VPN connect, before the network share is ready.",
        },
        new()
        {
            Id = "Z", Switch = "/Z", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Restartable mode",
            Summary = "A big file can resume where it stopped after a network drop.",
            Details =
                "Robocopy keeps track of how far it got in each file, so an interrupted copy resumes instead of " +
                "starting over. It's slower for many small files; use it for big files over networks or Wi-Fi.",
            Example = "Copying video files to a NAS over Wi-Fi.",
        },
        new()
        {
            Id = "B", Switch = "/B", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Backup mode",
            Summary = "Use backup privileges to copy files you'd otherwise get access denied on.",
            Details = "Lets an administrator copy files regardless of their permissions. Run the app as administrator for this.",
            Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "ZB", Switch = "/ZB", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Restartable, fall back to backup",
            Summary = "Use /Z, and switch to /B for files where access is denied.",
            Details = "Combines restartable mode with backup mode as a fallback. Needs administrator rights for the backup part.",
        },
        new()
        {
            Id = "J", Switch = "/J", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Unbuffered I/O",
            Summary = "Faster for very large files (several GB); slower for small ones.",
            Details = "Bypasses the Windows file cache. Recommended for very large files such as disk images and videos.",
        },
        new()
        {
            Id = "LFSM", Switch = "/LFSM", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Low free space mode",
            Summary = "Pause instead of failing when the destination is almost full.",
            Details = "Robocopy pauses when the destination drive would get too full, rather than failing with 'disk full'.",
        },
        new()
        {
            Id = "IPG", Switch = "/IPG", Kind = OptionKind.Number, Category = ReliabilityCategory,
            Title = "Slow down for network",
            Summary = "Wait this many milliseconds between blocks to free up a slow line.",
            Details = "Inter-packet gap: keeps a copy over a slow VPN or line from using all the bandwidth. Can't be used with /MT.",
            DefaultValue = "50", Placeholder = "ms",
        },
        new()
        {
            Id = "COMPRESS", Switch = "/COMPRESS", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Network compression",
            Summary = "Compress data on the wire to SMB shares that support it.",
            Details = "Uses SMB compression when copying to or from a network share that supports it (Windows 11 / Server 2022 and newer).",
        },
        new()
        {
            Id = "NOOFFLOAD", Switch = "/NOOFFLOAD", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "No copy offload",
            Summary = "Don't let the storage system do the copy itself.",
            Details = "Turns off Windows Copy Offload. Only needed when a storage device handles offloaded copies badly.",
        },
        new()
        {
            Id = "FAT", Switch = "/FAT", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Short 8.3 names",
            Summary = "Create destination files with old-style 8.3 names only.",
            Details = "Only for very old systems that can't read long file names.",
        },
        new()
        {
            Id = "SL", Switch = "/SL", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Copy file links as links",
            Summary = "Copy symbolic links themselves instead of the files they point to.",
            Details = "Without /SL a symbolic link is followed and the target file's content is copied.",
        },
        new()
        {
            Id = "SJ", Switch = "/SJ", Kind = OptionKind.Flag, Category = ReliabilityCategory,
            Title = "Copy junctions as junctions",
            Summary = "Copy junction points themselves instead of their contents.",
            Details = "Without /SJ a junction is followed and the folder it points to is copied.",
        },

        // ───────────────────────── Logging and output ─────────────────────────
        new()
        {
            Id = "L", Switch = "/L", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Dry run (list only)",
            Summary = "Show what would be copied or deleted, without changing anything.",
            Details =
                "Robocopy goes through everything and reports what it WOULD do, but copies, deletes and changes nothing. " +
                "Always a good idea before a first /MIR or /MOVE. The Dry run button adds /L for you.",
        },
        new()
        {
            Id = "LOG", Switch = "/LOG", Kind = OptionKind.Text, Category = LoggingCategory,
            Title = "Log to file (overwrite)",
            Summary = "Write the output to a log file, replacing an existing one.",
            Details =
                "Sends robocopy's output to a file instead of the screen (add /TEE to get both). " +
                "Write {date} in the name to get a new file for each run, e.g. D:\\Backup\\copy_{date}.log. " +
                "With this app, {date} becomes the start time like 2026-12-17_10-30-00.",
            DefaultValue = "%TEMP%\\CopySyncGUI_{date}.log", IsFilePath = true, Placeholder = "path to .log file",
        },
        new()
        {
            Id = "LOGAPPEND", Switch = "/LOG+", Kind = OptionKind.Text, Category = LoggingCategory,
            Title = "Log to file (append)",
            Summary = "Add the output to the end of a log file.",
            Details = "Like /LOG, but keeps what's already in the file. Good for one log that collects every run.",
            DefaultValue = "%TEMP%\\CopySyncGUI.log", IsFilePath = true, Placeholder = "path to .log file",
        },
        new()
        {
            Id = "UNILOG", Switch = "/UNILOG", Kind = OptionKind.Text, Category = LoggingCategory,
            Title = "Unicode log file",
            Summary = "Like /LOG, but written as Unicode so all characters survive.",
            Details = "Use this instead of /LOG when file names contain characters outside your code page (Chinese, emoji …).",
            DefaultValue = "%TEMP%\\CopySyncGUI_{date}.log", IsFilePath = true, Placeholder = "path to .log file",
        },
        new()
        {
            Id = "TEE", Switch = "/TEE", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Show output and log",
            Summary = "When logging to a file, also show the output here.",
            Details = "Without /TEE, a job with /LOG prints nothing on the screen. This app shows the output when /TEE is on.",
        },
        new()
        {
            Id = "NP", Switch = "/NP", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No percentage",
            Summary = "Don't print % progress for each file. Keeps logs readable.",
            Details = "The per-file percentages fill log files with noise. This app doesn't show them as lines either way.",
        },
        new()
        {
            Id = "ETA", Switch = "/ETA", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Show estimated time",
            Summary = "Show the estimated time of arrival for each file.",
            Details = "Prints when the copy of each file is expected to finish. Useful for big files.",
        },
        new()
        {
            Id = "NFL", Switch = "/NFL", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No file list",
            Summary = "Don't list each file. Much faster output with many files.",
            Details = "Printing hundreds of thousands of file names takes real time. /NFL /NDL keeps only the summary.",
        },
        new()
        {
            Id = "NDL", Switch = "/NDL", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No folder list",
            Summary = "Don't list each folder.",
            Details = "Leaves folder names out of the output.",
        },
        new()
        {
            Id = "NJH", Switch = "/NJH", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No job header",
            Summary = "Leave out the header with the job's settings.",
            Details = "Removes the block at the start that lists source, destination and options.",
        },
        new()
        {
            Id = "NJS", Switch = "/NJS", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No job summary",
            Summary = "Leave out the summary table at the end.",
            Details = "Removes the totals table (copied, skipped, failed …) at the end of the run.",
        },
        new()
        {
            Id = "V", Switch = "/V", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Verbose",
            Summary = "Also list files that were skipped.",
            Details = "Shows every file robocopy looked at, including skipped ones. Good for finding out why a file wasn't copied.",
        },
        new()
        {
            Id = "X", Switch = "/X", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Report extra files",
            Summary = "List all extra files, not just the ones that are selected.",
            Details = "Lists every file that exists only in the destination.",
        },
        new()
        {
            Id = "TS", Switch = "/TS", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Show timestamps",
            Summary = "Include each source file's timestamp in the output.",
            Details = "Adds the source file's date and time to each line.",
        },
        new()
        {
            Id = "FP", Switch = "/FP", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Show full paths",
            Summary = "Show each file's full path, not just its name.",
            Details = "Makes log lines longer but easier to search.",
        },
        new()
        {
            Id = "BYTES", Switch = "/BYTES", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Sizes in bytes",
            Summary = "Show sizes as exact bytes instead of k, m, g.",
            Details = "Useful when you compare totals in a script.",
        },
        new()
        {
            Id = "NS", Switch = "/NS", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No sizes",
            Summary = "Don't show file sizes.",
            Details = "Leaves sizes out of the output.",
        },
        new()
        {
            Id = "NC", Switch = "/NC", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "No classes",
            Summary = "Don't show the file class (New File, Newer, Extra …).",
            Details = "Leaves out the column that says why a file is listed.",
        },
        new()
        {
            Id = "UNICODE", Switch = "/UNICODE", Kind = OptionKind.Flag, Category = LoggingCategory,
            Title = "Unicode output",
            Summary = "Print output as Unicode.",
            Details = "Mainly useful together with the console; this app reads robocopy's output correctly without it.",
        },

        // ───────────────────────── Scheduling ─────────────────────────
        new()
        {
            Id = "MON", Switch = "/MON", Kind = OptionKind.Number, Category = SchedulingCategory,
            Title = "Repeat after n changes",
            Summary = "Keep running, and copy again when more than n changes are seen.",
            Details =
                "Robocopy doesn't stop after the first pass but keeps watching the source, and runs again when it has " +
                "seen more than n changes. The job runs until you press Stop.",
            DefaultValue = "1", Placeholder = "changes", Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "MOT", Switch = "/MOT", Kind = OptionKind.Number, Category = SchedulingCategory,
            Title = "Repeat every n minutes",
            Summary = "Keep running, and copy again every n minutes if anything changed.",
            Details = "Like /MON, but time-based. The job runs until you press Stop.",
            DefaultValue = "10", Placeholder = "minutes", Risk = OptionRisk.Caution,
        },
        new()
        {
            Id = "RH", Switch = "/RH", Kind = OptionKind.Text, Category = SchedulingCategory,
            Title = "Run hours",
            Summary = "Only copy between these times, e.g. 2200-0600.",
            Details =
                "Times are hhmm-hhmm in 24-hour format. Outside the window robocopy waits. Use /PF to also check the " +
                "time between files, so a long job pauses when the window closes.",
            DefaultValue = "2200-0600", Placeholder = "hhmm-hhmm",
        },
        new()
        {
            Id = "PF", Switch = "/PF", Kind = OptionKind.Flag, Category = SchedulingCategory,
            Title = "Check run hours per file",
            Summary = "Check the /RH window before each file, not just at the start.",
            Details = "With /RH, robocopy then stops copying when the window ends, also in the middle of a job.",
        },
    ];
}
