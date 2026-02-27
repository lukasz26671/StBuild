namespace StBuild.Utils;

public static class FileWalker
{
    public static IEnumerable<string> EnumerateFiles(string root, IReadOnlyCollection<string> excludeDirNames)
    {
        var stack = new Stack<string>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var dir = stack.Pop();

            foreach (var sub in Directory.EnumerateDirectories(dir))
            {
                var name = Path.GetFileName(sub);
                if (excludeDirNames.Contains(name, StringComparer.OrdinalIgnoreCase))
                    continue;

                stack.Push(sub);
            }

            foreach (var file in Directory.EnumerateFiles(dir))
                yield return file;
        }
    }
}