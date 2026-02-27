using Spectre.Console;
using Spectre.Console.Rendering;

namespace StBuild.Ui;

public sealed class LiveUi
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (StepStatus status, string details)> _steps = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _log = new();
    private readonly int _maxLog;
    private FileLog? _fileLog;
    
    private int _version;
    private int _lastRenderedVersion;

    // ile linii logu wypisać po zakończeniu (żeby nie zalać konsoli)
    private readonly int _dumpLogLinesOnExit;

    public void AttachFileLog(FileLog fileLog)
    {
        _fileLog = fileLog;
    }
    
    public LiveUi(int maxLogLines = 500, int dumpLogLinesOnExit = 200)
    {
        _maxLog = maxLogLines;
        _dumpLogLinesOnExit = dumpLogLinesOnExit;
    }

    public void DefineSteps(IEnumerable<string> stepNames)
    {
        lock (_gate)
        {
            _steps.Clear();
            foreach (var s in stepNames)
                _steps[s] = (StepStatus.Pending, "");

            _version++;
        }
    }

    public void SetStep(string name, StepStatus status, string? details = null)
    {
        lock (_gate)
        {
            if (!_steps.ContainsKey(name))
                _steps[name] = (StepStatus.Pending, "");

            _steps[name] = (status, details ?? _steps[name].details);
            _version++;
        }
    }

    public void Log(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;

        lock (_gate)
        {
            // przycinamy ekstremalnie długie linie (stacktrace potrafi zabić czytelność)
            if (line.Length > 1200)
                line = line[..1200] + "…";

            _log.Add(line);
            _fileLog?.Write(line);
            
            if (_log.Count > _maxLog)
                _log.RemoveRange(0, _log.Count - _maxLog);

            _version++;
        }
    }

    public async Task RunLive(Func<CancellationToken, Task> body, CancellationToken ct)
    {
        await AnsiConsole.Live(RenderStepsOnly())
            .AutoClear(false) // zostaw na ekranie finalny status
            .Overflow(VerticalOverflow.Ellipsis)
            .StartAsync(async ctx =>
            {
                using var refreshCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                var refreshCt = refreshCts.Token;

                var refreshLoop = Task.Run(async () =>
                {
                    try
                    {
                        while (!refreshCt.IsCancellationRequested)
                        {
                            bool shouldRender;
                            lock (_gate)
                            {
                                shouldRender = _version != _lastRenderedVersion;
                                if (shouldRender) _lastRenderedVersion = _version;
                            }

                            if (shouldRender)
                                ctx.UpdateTarget(RenderStepsOnly());

                            await Task.Delay(100, refreshCt); // 10 fps
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // normalne przy cancel
                    }
                }, CancellationToken.None);

                try
                {
                    await body(ct);
                }
                finally
                {
                    // zatrzymaj refresh niezależnie od ct z zewnątrz
                    await refreshCts.CancelAsync();

                    try
                    {
                        await refreshLoop;
                    }
                    catch (OperationCanceledException)
                    {
                        // Expected when cancellation is requested
                    }

                    ctx.UpdateTarget(RenderStepsOnly());
                }
            });

        DumpLogAfterLive();
    }

    private IRenderable RenderStepsOnly()
    {
        List<(string name, StepStatus status, string details)> snapshot;

        lock (_gate)
        {
            snapshot = _steps.Select(k => (k.Key, k.Value.status, k.Value.details)).ToList();
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .Expand();

        table.AddColumn(new TableColumn("Step").NoWrap());
        table.AddColumn(new TableColumn("Status").NoWrap());
        table.AddColumn(new TableColumn("Details"));

        foreach (var s in snapshot)
        {
            var status = s.status switch
            {
                StepStatus.Pending => "[grey]pending[/]",
                StepStatus.Running => "[yellow]running[/]",
                StepStatus.Ok => "[green]ok[/]",
                StepStatus.Fail => "[red]fail[/]",
                _ => "?"
            };

            table.AddRow(
                Markup.Escape(s.name),
                status,
                Markup.Escape(s.details)
            );
        }

        return table;
    }

    private void DumpLogAfterLive()
    {
        List<string> logSnapshot;
        lock (_gate)
        {
            var take = Math.Min(_dumpLogLinesOnExit, _log.Count);
            logSnapshot = take == 0 ? new List<string>() : _log.GetRange(_log.Count - take, take);
        }

        if (logSnapshot.Count == 0)
            return;

        Console.WriteLine();
        Console.WriteLine("--- log (latest) ---");

        foreach (var l in logSnapshot)
            Console.WriteLine(l);
    }
}

public enum StepStatus { Pending, Running, Ok, Fail }