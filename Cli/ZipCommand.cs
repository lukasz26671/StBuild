using Spectre.Console;
using Spectre.Console.Cli;
using StBuild.Services;

namespace StBuild.Cli;

public sealed class ZipCommand : Command<ZipSettings>
{
    public override int Execute(CommandContext context, ZipSettings settings, CancellationToken ct)
    {
        var svc = new ZipService();
        svc.CreateZip(Path.GetFullPath(settings.Root), Path.GetFullPath(settings.Out), settings.Level);

        AnsiConsole.MarkupLine($"[green]Zip created:[/] {Markup.Escape(Path.GetFullPath(settings.Out))}");
        return 0;
    }
}