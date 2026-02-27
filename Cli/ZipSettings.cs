using Spectre.Console.Cli;
using System.ComponentModel;

namespace StBuild.Cli;

public sealed class ZipSettings : CommandSettings
{
    [CommandOption("--root <ROOT>")]
    [Description("Source directory to zip")]
    public string Root { get; set; } = ".";

    [CommandOption("--out <OUT>")]
    [Description("Zip file path")]
    public string Out { get; set; } = "out.zip";

    [CommandOption("--level <LEVEL>")]
    [Description("fast | optimal | max | none")]
    public string Level { get; set; } = "fast";
}