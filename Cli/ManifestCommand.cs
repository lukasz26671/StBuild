using Spectre.Console;
using Spectre.Console.Cli;
using StBuild.Services;
using StBuild.Utils;

namespace StBuild.Cli;

public sealed class ManifestCommand : Command<ManifestSettings>
{
    public override int Execute(CommandContext context, ManifestSettings settings, CancellationToken ct)
    {
        var exclude = settings.Exclude
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var svc = new ManifestService(exclude);

        var root = Path.GetFullPath(settings.Root);
        var outFile = Path.GetFullPath(settings.Out);

        var manifest = svc.CreateManifest(root);
        ConfigLoader.SaveManifest(manifest, outFile);

        AnsiConsole.MarkupLine($"[green]Manifest saved:[/] {Markup.Escape(outFile)}");
        AnsiConsole.MarkupLine($"Files: {manifest.Files.Count}");
        return 0;
    }
}