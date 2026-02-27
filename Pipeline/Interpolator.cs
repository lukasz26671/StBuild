using System.Text.RegularExpressions;

namespace StBuild.Pipeline;

public static partial class Interpolator
{
    private static readonly Regex Rx = InterpolatorRegex();

    public static string Apply(string input, IReadOnlyDictionary<string, string> vars)
    {
        return Rx.Replace(input, m =>
        {
            var key = m.Groups[1].Value;
            return vars.TryGetValue(key, out var v) ? v : m.Value;
        });
    }

    public static List<string> Apply(List<string> args, IReadOnlyDictionary<string, string> vars)
        => args.Select(a => Apply(a, vars)).ToList();
    
    [GeneratedRegex(@"\{([A-Za-z0-9_\-]+)\}", RegexOptions.Compiled)]
    private static partial Regex InterpolatorRegex();
}