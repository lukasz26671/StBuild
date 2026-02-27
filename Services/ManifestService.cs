﻿using StBuild.Domain;
using StBuild.Utils;

namespace StBuild.Services;

public sealed class ManifestService
{
    private readonly IReadOnlyCollection<string> _excludeDirNames;

    public ManifestService(IReadOnlyCollection<string> excludeDirNames)
    {
        _excludeDirNames = excludeDirNames;
    }

    public Manifest CreateManifest(string rootDir)
    {
        var root = Path.GetFullPath(rootDir);

        var files = FileWalker.EnumerateFiles(root, _excludeDirNames)
            .Select(p => BuildEntry(root, p))
            .ToList();

        return new Manifest(1, DateTime.UtcNow, files);
    }

    public int CopyDiff(string rootDir, Manifest baseline, string outDir, bool fastPath)
    {
        var root = Path.GetFullPath(rootDir);
        PathUtils.EnsureEmptyDir(outDir);

        var baselineMap = baseline.Files.ToDictionary(f => f.Path, f => f, StringComparer.Ordinal);

        var changed = 0;

        foreach (var abs in FileWalker.EnumerateFiles(root, _excludeDirNames))
        {
            var rel = PathUtils.ToRelForward(root, abs);
            var fi = new FileInfo(abs);

            if (!baselineMap.TryGetValue(rel, out var old))
            {
                CopyOne(abs, outDir, rel);
                changed++;
                continue;
            }

            if (fastPath && old.Size == fi.Length && old.LastWriteUtcTicks == fi.LastWriteTimeUtc.Ticks)
                continue;

            var sha = Hasher.Sha256Hex(abs);
            if (!string.Equals(sha, old.Sha256Hex, StringComparison.Ordinal))
            {
                CopyOne(abs, outDir, rel);
                changed++;
            }
        }

        return changed;
    }

    private static FileEntry BuildEntry(string root, string absPath)
    {
        var fi = new FileInfo(absPath);
        return new FileEntry(
            PathUtils.ToRelForward(root, absPath),
            fi.Length,
            fi.LastWriteTimeUtc.Ticks,
            Hasher.Sha256Hex(absPath)
        );
    }

    private static void CopyOne(string abs, string outDir, string relForward)
    {
        var dest = Path.Combine(outDir, relForward.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.Copy(abs, dest, overwrite: true);
    }
}