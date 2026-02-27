using Spectre.Console;
using Spectre.Console;
using Spectre.Console.Cli;
using StBuild.Core;
using StBuild.Pipeline;
using StBuild.Services;
using StBuild.Ui;

namespace StBuild.Cli;

public sealed class BuildCommand : AsyncCommand<BuildSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, BuildSettings settings, CancellationToken ct)
    {
        var ui = new LiveUi(maxLogLines: 300);
        var runner = new ProcessRunner();
        var zipSvc = new ZipService();

        var pipelineName = !string.IsNullOrWhiteSpace(settings.PipelineName)
            ? settings.PipelineName!.Trim()
            : settings.Mode.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(settings.PipelineName) && pipelineName is not ("full" or "trimmed"))
        {
            AnsiConsole.MarkupLine("[red]Invalid --mode[/]. Use full|trimmed");
            return 2;
        }

        var pipelinePath = Path.GetFullPath(settings.Pipeline ?? "pipeline.json");
        if (!File.Exists(pipelinePath))
        {
            AnsiConsole.MarkupLine($"[red]pipeline.json not found[/]: {Markup.Escape(pipelinePath)}");
            return 2;
        }

        var pipelineDir = Path.GetDirectoryName(pipelinePath)!;

        PipelineConfig pipeCfg;
        try
        {
            pipeCfg = PipelineLoader.Load(pipelinePath);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Pipeline config error:[/] {Markup.Escape(ex.Message)}");
            return 2;
        }
        var stepRunner = new StepRunner(
            ui,
            runner,
            zipSvc,
            excludeDirs => new ManifestService(excludeDirs)
        );
        
        var artifactsDir = Path.Combine(pipelineDir, "artifacts");
        using var fileLog = new FileLog(artifactsDir);
        ui.AttachFileLog(fileLog);

        var result = 0;

        try
        {
            await ui.RunLive(async _ =>
            {
                result = await stepRunner.RunAsync(pipeCfg, pipelineName, pipelineDir, ct);
            }, ct);
        }
        catch (Exception ex)
        {
            fileLog.Write("");
            fileLog.Write("=== UNHANDLED EXCEPTION ===");
            fileLog.Write(ex.ToString());
            result = 1;
        }

        AnsiConsole.MarkupLine(result == 0
            ? "[green]Build completed[/]"
            : $"[red]Build failed[/]  [grey](see log: {Markup.Escape(fileLog.Path)})[/]");

        var path = fileLog.Path;
        if (AnsiConsole.Profile.Capabilities.Links)
        {
            var uri = $"file:///{path.Replace("\\", "/")}";
            var link = new Text(path, new Style(Color.Grey, link: uri));

            AnsiConsole.Markup("[grey]Full log:[/] ");
            AnsiConsole.Write(link);
            AnsiConsole.WriteLine();
        }
        else
        {
            Console.WriteLine();
            Console.WriteLine($"Full log: {path}");
        }

        return result;
    }
}