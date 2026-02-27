using Spectre.Console;
using Spectre.Console.Cli;
using StBuild.Services;
using StBuild.Utils;

namespace StBuild.Cli;

public sealed class DiffCommand : Command<DiffSettings>
{
    public override int Execute(CommandContext context, DiffSettings settings, CancellationToken ct)
    {
        var exclude = settings.Exclude
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var svc = new ManifestService(exclude);

        var root = Path.GetFullPath(settings.Root);
        var baselinePath = Path.GetFullPath(settings.Baseline);
        var outDir = Path.GetFullPath(settings.OutDir);

        var baseline = ConfigLoader.LoadManifest(baselinePath);
        var changed = svc.CopyDiff(root, baseline, outDir, settings.Fast);

        AnsiConsole.MarkupLine($"[green]Diff created:[/] {Markup.Escape(outDir)}");
        AnsiConsole.MarkupLine($"Changed/new files: {changed}");
        return 0;
    }
}