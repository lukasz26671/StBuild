using System.Text;

namespace StBuild.Ui;

public sealed class FileLog : IDisposable
{
    private readonly object _gate = new();
    private readonly StreamWriter _writer;

    public string Path { get; }

    public FileLog(string directory)
    {
        Directory.CreateDirectory(directory);

        var name = $"build-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.log";
        Path = System.IO.Path.Combine(directory, name);

        var fs = new FileStream(Path, FileMode.Create, FileAccess.Write, FileShare.Read);
        _writer = new StreamWriter(fs, new UTF8Encoding(false))
        {
            AutoFlush = true
        };

        Write($"=== Build started {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
    }

    public void Write(string line)
    {
        lock (_gate)
        {
            _writer.WriteLine(line);
        }
    }

    public void Dispose()
    {
        Console.WriteLine($"=== Build finished {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
        Console.WriteLine($"");
        try
        {
            _writer?.Dispose();
        } catch {/**/}
    }
}