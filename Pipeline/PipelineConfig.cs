using System.Text.Json.Serialization;

namespace StBuild.Pipeline;

public sealed class PipelineConfig
{
    public Dictionary<string, string> Vars { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<Step>> Pipelines { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class Step
{
    public string Type { get; set; } = "";        // dotnet | exec | version | manifest | diff | zip | fs
    public string Name { get; set; } = "";        // shown in UI
    public string? Cwd { get; set; }              // optional

    // generic command execution
    public string? File { get; set; }             // for exec
    public List<string>? Args { get; set; }       // for dotnet/exec

    // version
    public string? Strategy { get; set; }         // gitversion
    public string? ShowVariable { get; set; }     // FullSemVer
    public string? OutVar { get; set; }           // version

    // manifest
    public string? Root { get; set; }
    public string? Out { get; set; }
    public List<string>? ExcludeDirs { get; set; }

    // diff
    public string? Baseline { get; set; }
    public string? OutDir { get; set; }
    public bool? FastPath { get; set; }

    // zip
    public string? Level { get; set; }
}