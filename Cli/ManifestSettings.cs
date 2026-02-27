using Spectre.Console.Cli;
using System.ComponentModel;

namespace StBuild.Cli;

public sealed class ManifestSettings : CommandSettings
{
    [CommandOption("--root <ROOT>")]
    [Description("Root directory to scan")]
    public string Root { get; set; } = ".";

    [CommandOption("--out <OUT>")]
    [Description("Output manifest file")]
    public string Out { get; set; } = "baseline.json";

    [CommandOption("--exclude <EXCLUDE>")]
    [Description("Comma-separated excluded directory names")]
    public string Exclude { get; set; } = "_state,.git";
}