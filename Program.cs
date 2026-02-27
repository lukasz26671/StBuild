using Spectre.Console;
using Spectre.Console.Cli;
using StBuild.Cli;
using StBuild.Ui;

StBuild.Ui.ConsoleAnsi.EnableVirtualTerminal();
var app = new CommandApp();

app.Configure(config =>
{
    config.SetApplicationName("stbuild");

    config.AddCommand<BuildCommand>("build")
        .WithDescription("Run build pipeline");

    config.AddCommand<ManifestCommand>("manifest")
        .WithDescription("Create baseline manifest");

    config.AddCommand<DiffCommand>("diff")
        .WithDescription("Create trimmed diff");

    config.AddCommand<ZipCommand>("zip")
        .WithDescription("Zip folder");
});

return app.Run(args);