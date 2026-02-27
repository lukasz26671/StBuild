using StBuild.Core;
using StBuild.Services;
using StBuild.Ui;
using StBuild.Utils;

namespace StBuild.Pipeline;

public sealed class StepRunner
{
    private readonly LiveUi _ui;
    private readonly ProcessRunner _runner;
    private readonly ZipService _zip;
    private readonly Func<IReadOnlyCollection<string>, ManifestService> _manifestFactory;

    public StepRunner(
        LiveUi ui,
        ProcessRunner runner,
        ZipService zip,
        Func<IReadOnlyCollection<string>, ManifestService> manifestFactory)
    {
        _ui = ui;
        _runner = runner;
        _zip = zip;
        _manifestFactory = manifestFactory;
    }

    public async Task<int> RunAsync(
        PipelineConfig cfg,
        string pipelineName,
        string pipelineFileDir,
        CancellationToken ct)
    {
        if (!cfg.Pipelines.TryGetValue(pipelineName, out var steps))
            throw new InvalidOperationException($"Pipeline '{pipelineName}' not found in config");

        // vars start
        var vars = new Dictionary<string, string>(cfg.Vars, StringComparer.OrdinalIgnoreCase);

        // make repo default relative to pipeline location
        vars.TryAdd("repo", ".");

        // resolve repo to absolute based on pipeline file directory
        var repoAbs = Path.GetFullPath(Path.Combine(pipelineFileDir, vars["repo"]));
        vars["repo"] = repoAbs;

        // define steps in UI
        _ui.DefineSteps(steps.Select(s => s.Name));

        foreach (var step in steps)
        {
            ct.ThrowIfCancellationRequested();

            _ui.SetStep(step.Name, StepStatus.Running);

            try
            {
                var exit = await RunOneAsync(step, vars, pipelineFileDir, ct);
                if (exit != 0)
                {
                    _ui.SetStep(step.Name, StepStatus.Fail, $"exit {exit}");
                    return exit;
                }

                _ui.SetStep(step.Name, StepStatus.Ok);
            }
            catch (Exception ex)
            {
                _ui.Log("ERROR: " + ex.Message);
                _ui.SetStep(step.Name, StepStatus.Fail);
                return 1;
            }
        }

        return 0;
    }

    private async Task<int> RunOneAsync(Step step, Dictionary<string, string> vars, string pipelineDir, CancellationToken ct)
    {
        var type = step.Type.Trim().ToLowerInvariant();

        if (type == "dotnet")
        {
            var cwd = ResolveCwd(step.Cwd, vars, pipelineDir);
            var args = step.Args ?? throw new InvalidOperationException($"{step.Name}: args missing");
            var resolved = Interpolator.Apply(args, vars);
            var argLine = JoinArgs(resolved);

            return await _runner.RunAsync("dotnet", argLine, cwd, _ui.Log, s => _ui.Log("[stderr] " + s), ct);
        }

        if (type == "exec")
        {
            var cwd = ResolveCwd(step.Cwd, vars, pipelineDir);
            var file = step.File ?? throw new InvalidOperationException($"{step.Name}: file missing");
            var args = step.Args ?? new List<string>();
            var resolvedFile = Interpolator.Apply(file, vars);
            var resolvedArgs = Interpolator.Apply(args, vars);
            var argLine = JoinArgs(resolvedArgs);

            return await _runner.RunAsync(resolvedFile, argLine, cwd, _ui.Log, s => _ui.Log("[stderr] " + s), ct);
        }

        if (type == "version")
        {
            var cwd = ResolveCwd(step.Cwd, vars, pipelineDir);
            var strategy = (step.Strategy ?? "gitversion").ToLowerInvariant();
            if (strategy != "gitversion")
                throw new InvalidOperationException($"{step.Name}: unsupported version strategy '{strategy}'");

            var show = step.ShowVariable ?? "FullSemVer";
            var outVar = step.OutVar ?? "version";

            var lines = new List<string>();
            var exit = await _runner.RunAsync(
                "dotnet",
                JoinArgs(new List<string> { "gitversion", "/output", "json", "/showvariable", show }),
                cwd,
                s => { if (!string.IsNullOrWhiteSpace(s)) lines.Add(s); _ui.Log(s); },
                e => _ui.Log("[stderr] " + e),
                ct);

            if (exit != 0) return exit;

            var value = lines.LastOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim();
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"{step.Name}: gitversion returned empty value");

            vars[outVar] = value!;
            _ui.Log($"[var] {outVar}={value}");
            return 0;
        }

        if (type == "manifest")
        {
            var root = Interpolator.Apply(step.Root ?? throw new InvalidOperationException($"{step.Name}: root missing"), vars);
            var outFile = Interpolator.Apply(step.Out ?? throw new InvalidOperationException($"{step.Name}: out missing"), vars);
            var exclude = step.ExcludeDirs ?? new List<string> { "_state", ".git" };

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile))!);

            var svc = _manifestFactory(exclude);
            var manifest = svc.CreateManifest(Path.GetFullPath(root));
            ConfigLoader.SaveManifest(manifest, Path.GetFullPath(outFile));

            _ui.Log($"manifest saved: {outFile}");
            return 0;
        }

        if (type == "diff")
        {
            var root = Interpolator.Apply(step.Root ?? throw new InvalidOperationException($"{step.Name}: root missing"), vars);
            var baseline = Interpolator.Apply(step.Baseline ?? throw new InvalidOperationException($"{step.Name}: baseline missing"), vars);
            var outDir = Interpolator.Apply(step.OutDir ?? throw new InvalidOperationException($"{step.Name}: outDir missing"), vars);

            if (!File.Exists(Path.GetFullPath(baseline)))
                throw new InvalidOperationException($"{step.Name}: baseline not found: {baseline}");

            var exclude = step.ExcludeDirs ?? new List<string> { "_state", ".git" };
            var fast = step.FastPath ?? true;

            var svc = _manifestFactory(exclude);
            var baseManifest = ConfigLoader.LoadManifest(Path.GetFullPath(baseline));
            var changed = svc.CopyDiff(Path.GetFullPath(root), baseManifest, Path.GetFullPath(outDir), fast);

            _ui.Log($"diff created: {outDir} (files: {changed})");
            return 0;
        }

        if (type == "zip")
        {
            var root = Interpolator.Apply(step.Root ?? throw new InvalidOperationException($"{step.Name}: root missing"), vars);
            var outFile = Interpolator.Apply(step.Out ?? throw new InvalidOperationException($"{step.Name}: out missing"), vars);
            var level = step.Level ?? "fast";

            _zip.CreateZip(Path.GetFullPath(root), Path.GetFullPath(outFile), level);
            _ui.Log($"zip created: {outFile}");
            return 0;
        }

        throw new InvalidOperationException($"{step.Name}: unknown step type '{step.Type}'");
    }

    private static string ResolveCwd(string? cwdRaw, IReadOnlyDictionary<string, string> vars, string pipelineDir)
    {
        var cwd = cwdRaw ?? "{repo}";
        cwd = Interpolator.Apply(cwd, vars);
        // if still relative, resolve relative to pipeline file location
        return Path.GetFullPath(Path.Combine(pipelineDir, cwd));
    }

    private static string JoinArgs(List<string> args)
    {
        // minimal quoting for windows
        static string Q(string s) => s.Contains(' ') ? $"\"{s}\"" : s;
        return string.Join(' ', args.Select(Q));
    }
}