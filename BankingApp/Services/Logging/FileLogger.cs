namespace BankingApp.Services.Logging;

/// <summary>
/// Appends timestamped lines to a log file. Every method swallows its own
/// exceptions on purpose: logging is a side-effect that must never be the
/// reason the actual banking operation fails or the app crashes. If writing
/// the log itself fails (e.g. disk full, no permissions) we fall back to
/// printing to the console instead of throwing.
/// </summary>
public class FileLogger : ILogger
{
    private readonly string _logFilePath;
    private readonly object _writeLock = new();

    public FileLogger(string logFilePath)
    {
        _logFilePath = logFilePath;
        var directory = Path.GetDirectoryName(_logFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public void Info(string message) => Write("INFO", message);

    public void Warn(string message) => Write("WARN", message);

    public void Error(string message, Exception? exception = null)
    {
        var fullMessage = exception is null ? message : $"{message} | {exception.GetType().Name}: {exception.Message}";
        Write("ERROR", fullMessage);
    }

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        try
        {
            lock (_writeLock)
            {
                File.AppendAllText(_logFilePath, line + Environment.NewLine);
            }
        }
        catch
        {
            // Last resort: never let a logging failure take down the app.
            Console.WriteLine($"(log write failed) {line}");
        }
    }
}
