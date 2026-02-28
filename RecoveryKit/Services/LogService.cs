namespace RecoveryKit.Services;

/// <summary>
/// Provides logging to file and live UI streaming.
/// </summary>
public class LogService : IDisposable
{
    private readonly string _logDirectory;
    private StreamWriter? _writer;
    private readonly object _lock = new();
    private bool _disposed;

    public string? CurrentLogPath { get; private set; }
    public event Action<string>? LogEntryAdded;

    public LogService()
    {
        _logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RecoveryKit", "Logs");
        Directory.CreateDirectory(_logDirectory);
    }

    public void StartSession()
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        CurrentLogPath = Path.Combine(_logDirectory, $"recovery_{timestamp}.log");
        _writer = new StreamWriter(CurrentLogPath, append: true) { AutoFlush = true };
        Log($"=== Recovery Kit Session Started: {DateTime.Now:F} ===");
        Log($"=== Computer: {Environment.MachineName} | User: {Environment.UserName} ===");
        Log($"=== OS: {Environment.OSVersion} ===");
        Log("");
    }

    public void Log(string message)
    {
        var timestamped = $"[{DateTime.Now:HH:mm:ss}] {message}";
        lock (_lock)
        {
            try
            {
                _writer?.WriteLine(timestamped);
            }
            catch { }
        }
        LogEntryAdded?.Invoke(timestamped);
    }

    public void LogRaw(string message)
    {
        lock (_lock)
        {
            try
            {
                _writer?.WriteLine(message);
            }
            catch { }
        }
        LogEntryAdded?.Invoke(message);
    }

    public void LogSeparator()
    {
        LogRaw(new string('─', 60));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Log("");
        Log("=== Session Ended ===");
        _writer?.Flush();
        _writer?.Dispose();
    }
}
