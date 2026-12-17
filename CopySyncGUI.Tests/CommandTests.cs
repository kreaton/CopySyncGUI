using CopySyncGUI.Models;
using CopySyncGUI.Services;

namespace CopySyncGUI.Tests;

public class CommandTests
{
    [Fact]
    public void Parses_sync_directories_command()
    {
        var s = CommandParser.Parse(@"robocopy C:\Users\me\source\repos D:\Backup\repos /S /MIR /FFT /Z /XA:H /W:5 /R:3 /MT /NP ""/LOG+:D:\Backup\sync.log""");

        Assert.Equal(@"C:\Users\me\source\repos", s.Source);
        Assert.Equal(@"D:\Backup\repos", s.Destination);
        Assert.Equal("/S", s.Options["SUBDIRS"]);
        Assert.Equal("/MIR", s.Options["MODE"]);
        Assert.Equal("H", s.Options["XA"]);
        Assert.Equal("3", s.Options["R"]);
        Assert.Equal("", s.Options["MT"]);
        Assert.Equal(@"D:\Backup\sync.log", s.Options["LOGAPPEND"]);
        Assert.Equal("", s.ExtraArguments);
    }

    [Fact]
    public void Parses_lists_quotes_filters_and_unknown_switches()
    {
        var s = CommandParser.Parse(@"& robocopy.exe ""C:\My Files"" ""E:\Back up"" *.jpg *.png /E /XD bin obj ""My Temp"" /XF *.tmp /XO /UNILOG+:x.log");

        Assert.Equal(@"C:\My Files", s.Source);
        Assert.Equal(@"E:\Back up", s.Destination);
        Assert.Equal(["*.jpg", "*.png"], s.FileFilters);
        Assert.Equal("bin\nobj\nMy Temp", s.Options["XD"]);
        Assert.Equal("*.tmp", s.Options["XF"]);
        Assert.True(s.Options.ContainsKey("XO"));
        Assert.Equal("/UNILOG+:x.log", s.ExtraArguments);
    }

    [Fact]
    public void Similar_switches_are_told_apart()
    {
        var s = CommandParser.Parse(@"robocopy a b /MOV /MIN:10 /MINAGE:5 /A /A+:R /COPY:DAT /COPYALL /E /ETA /LOG:l.txt");

        Assert.Equal("/MOV", s.Options["MODE"]);
        Assert.Equal("10", s.Options["MIN"]);
        Assert.Equal("5", s.Options["MINAGE"]);
        Assert.True(s.Options.ContainsKey("A"));
        Assert.Equal("R", s.Options["APLUS"]);
        Assert.Equal("DAT", s.Options["COPY"]);
        Assert.True(s.Options.ContainsKey("COPYALL"));
        Assert.Equal("/E", s.Options["SUBDIRS"]);
        Assert.True(s.Options.ContainsKey("ETA"));
        Assert.Equal("l.txt", s.Options["LOG"]);
    }

    [Fact]
    public void Build_and_parse_round_trip()
    {
        var original = CommandParser.Parse(@"robocopy ""C:\A B"" D:\C *.doc /MIR /XD ""x y"" z /MT:16 /R:3 /W:5 /COPY:DATS ""/LOG:C:\log dir\l.log"" /TEE");
        var rebuilt = CommandParser.Parse(CommandBuilder.BuildCommandLine(original));

        Assert.Equal(original.Source, rebuilt.Source);
        Assert.Equal(original.Destination, rebuilt.Destination);
        Assert.Equal(original.FileFilters, rebuilt.FileFilters);
        Assert.Equal(original.Options.OrderBy(k => k.Key), rebuilt.Options.OrderBy(k => k.Key));
    }

    [Fact]
    public void Trailing_backslash_does_not_escape_the_quote()
    {
        var s = new JobSettings { Source = @"C:\My Folder\", Destination = @"D:\" };
        Assert.Equal(@"robocopy ""C:\My Folder"" D:\", CommandBuilder.BuildCommandLine(s));
    }

    [Fact]
    public void Dry_run_adds_L_once()
    {
        var s = new JobSettings { Source = "a", Destination = "b" };
        Assert.EndsWith(" /L", CommandBuilder.BuildArguments(s, dryRun: true));
        s.Options["L"] = "";
        Assert.Single(CommandBuilder.BuildArguments(s, dryRun: true).Split(' '), t => t == "/L");
    }

    [Fact]
    public void Date_placeholder_is_expanded_in_log_path()
    {
        var s = new JobSettings { Source = "a", Destination = "b" };
        s.Options["LOG"] = @"C:\logs\job_{date}.log";
        var args = CommandBuilder.BuildArguments(s, now: new DateTime(2026, 12, 17, 10, 30, 0));
        Assert.Contains(@"/LOG:C:\logs\job_2026-12-17_10-30-00.log", args);
    }

    [Fact]
    public void Every_scenario_parses_without_leftovers()
    {
        foreach (var scenario in Scenarios.All)
            Assert.Equal("", scenario.CreateSettings("a", "b").ExtraArguments);
    }

    [Fact]
    public void Validator_flags_mirror_and_same_folders()
    {
        var s = new JobSettings { Source = @"C:\Data", Destination = @"C:\Data\" };
        s.Options["MODE"] = "/MIR";
        var issues = JobValidator.Check(s);
        Assert.Contains(issues, i => i.Level == IssueLevel.Error && i.Text.Contains("same folder"));
        Assert.Contains(issues, i => i.Level == IssueLevel.Danger);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(3, false)]
    [InlineData(7, false)]
    [InlineData(8, true)]
    [InlineData(16, true)]
    public void Exit_codes_below_8_are_success(int code, bool failed) => Assert.Equal(failed, ExitCodes.IsFailure(code));

    [Fact]
    public void Catalog_ids_are_unique() =>
        Assert.Equal(OptionCatalog.All.Count, OptionCatalog.All.Select(o => o.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
}
