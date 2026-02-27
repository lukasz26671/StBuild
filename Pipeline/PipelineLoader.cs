using System.Text.Json;

namespace StBuild.Pipeline;

public static class PipelineLoader
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static PipelineConfig Load(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full))
            throw new FileNotFoundException("Pipeline file not found", full);

        var json = File.ReadAllText(full);
        return JsonSerializer.Deserialize<PipelineConfig>(json, Opts)
               ?? throw new InvalidOperationException("Failed to parse pipeline.json");
    }
}