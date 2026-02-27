using System.Diagnostics;

namespace StBuild.Core;

public sealed class ProcessRunner
{
    public async Task<int> RunAsync(
        string fileName,
        string arguments,
        string workingDirectory,
        Action<string> onStdOut,
        Action<string> onStdErr,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var p = new Process();
        p.StartInfo = psi;

        if (!p.Start())
            throw new InvalidOperationException($"Failed to start: {fileName}");

        var outTask = Task.Run(async () =>
        {
            while (!p.StandardOutput.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await p.StandardOutput.ReadLineAsync();
                if (line is null) break;
                onStdOut(line);
            }
        }, ct);

        var errTask = Task.Run(async () =>
        {
            while (!p.StandardError.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await p.StandardError.ReadLineAsync();
                if (line is null) break;
                onStdErr(line);
            }
        }, ct);

        await p.WaitForExitAsync(ct);
        await Task.WhenAll(outTask, errTask);

        return p.ExitCode;
    }
}