using Spectre.Console.Cli;
using System.ComponentModel;

namespace StBuild.Cli;

public sealed class DiffSettings : CommandSettings
{
    [CommandOption("--root <ROOT>")]
    [Description("Root directory to scan")]
    public string Root { get; set; } = ".";

    [CommandOption("--baseline <BASELINE>")]
    [Description("Baseline manifest file")]
    public string Baseline { get; set; } = "baseline.json";

    [CommandOption("--outDir <OUTDIR>")]
    [Description("Output directory for changed files")]
    public string OutDir { get; set; } = "diff_out";

    [CommandOption("--exclude <EXCLUDE>")]
    [Description("Comma-separated excluded directory names")]
    public string Exclude { get; set; } = "_state,.git";

    [CommandOption("--fast")]
    [Description("Fast path: compare size+mtime first")]
    public bool Fast { get; set; } = true;
}