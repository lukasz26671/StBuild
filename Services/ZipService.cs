using System.IO.Compression;

namespace StBuild.Services;

public sealed class ZipService
{
    public void CreateZip(string sourceDir, string zipPath, string level)
    {
        if (File.Exists(zipPath))
            File.Delete(zipPath);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(zipPath))!);

        CompressionLevel compressionLevel = level.ToLowerInvariant() switch
        {
            "fast" or "fastest" => CompressionLevel.Fastest,
            "optimal" => CompressionLevel.Optimal,
            "max" or "maximum" or "smallest" => CompressionLevel.SmallestSize,
            "none" => CompressionLevel.NoCompression,
            _ => CompressionLevel.Optimal
        };

        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);

        var root = Path.GetFullPath(sourceDir);

        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(root, file).Replace('\\', '/');
            var entry = zip.CreateEntry(rel, compressionLevel);
            entry.LastWriteTime = File.GetLastWriteTimeUtc(file);

            using var es = entry.Open();
            using var fs = File.OpenRead(file);
            fs.CopyTo(es);
        }
    }
}