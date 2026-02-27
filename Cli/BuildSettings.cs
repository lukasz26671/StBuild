using Spectre.Console.Cli;
using System.ComponentModel;

namespace StBuild.Cli;

public sealed class BuildSettings : CommandSettings
{
    [CommandOption("--mode <MODE>")]
    [Description("full | trimmed")]
    public string Mode { get; set; } = "full";

    [CommandOption("--no-zip")]
    [Description("Disable creating zip artifact")]
    public bool NoZip { get; set; } = false;

    [CommandOption("--pipeline <PIPELINE>")]
    [Description("Path to pipeline.json (optional). If provided, build runs pipeline engine.")]
    public string? Pipeline { get; set; }
    
    [CommandOption("--pipelineName <NAME>")]
    [Description("Pipeline to run from pipeline.json (e.g. full, trimmed). Defaults to --mode.")]
    public string? PipelineName { get; set; }
}