namespace StBuild.Utils;

public static class PathUtils
{
    public static string FullFromRepo(string repoRoot, string relative)
        => Path.GetFullPath(Path.Combine(repoRoot, relative));

    public static string ToRelForward(string root, string absPath)
        => Path.GetRelativePath(root, absPath).Replace('\\', '/');

    public static void EnsureEmptyDir(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
        Directory.CreateDirectory(path);
    }
}