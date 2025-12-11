using System.Text;

namespace DatabaseSchemaInsights.Infrastructure;

/// <summary>
/// Writes to both console and a file. Progress updates stay on one console line but are written as individual lines to the file.
/// </summary>
public sealed class DualLogger : IDisposable
{
    private readonly StreamWriter _writer;
    private readonly object _lock = new();

    public DualLogger(string outputPath)
    {
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _writer = new StreamWriter(outputPath, append: false, encoding: Encoding.UTF8) { AutoFlush = true };
    }

    public void Write(string message)
    {
        lock (_lock)
        {
            Console.Write(message);
            _writer.Write(message);
        }
    }

    public void WriteLine(string message = "")
    {
        lock (_lock)
        {
            Console.WriteLine(message);
            _writer.WriteLine(message);
        }
    }

    public void WriteProgress(string message)
    {
        lock (_lock)
        {
            try
            {
                if (Console.IsOutputRedirected)
                {
                    Console.WriteLine(message);
                }
                else
                {
                    var width = Math.Max(Console.BufferWidth - 1, 1);
                    var text = message.Length >= width ? message[..width] : message.PadRight(width);
                    var currentLine = Console.CursorTop;
                    Console.SetCursorPosition(0, currentLine);
                    Console.Write(text);
                }
            }
            catch
            {
                Console.Write($"\r{message}");
            }

            _writer.WriteLine(message);
        }
    }

    public void Dispose()
    {
        _writer.Dispose();
    }
}

