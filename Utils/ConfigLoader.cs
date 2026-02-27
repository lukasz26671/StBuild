using System.Text.Json;
using StBuild.Domain;

namespace StBuild.Utils;

public static class ConfigLoader
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
    public static void SaveManifest(Manifest manifest, string outFile)
    {
        var opts = new JsonSerializerOptions { WriteIndented = true };
        Directory.CreateDirectory(Path.GetDirectoryName(outFile)!);
        File.WriteAllText(outFile, JsonSerializer.Serialize(manifest, opts));
    }

    public static Manifest LoadManifest(string file)
    {
        var json = File.ReadAllText(file);
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<Manifest>(json, opts)
               ?? throw new InvalidOperationException("Invalid manifest JSON");
    }
}