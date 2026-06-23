namespace BankingApp.Services.Logging;

/// <summary>
/// Tiny logging abstraction. The assignment allows either a library
/// (NLog/Serilog/GrayLog) or "just write to a file" - we do the latter,
/// but behind an interface so swapping in a real library later only
/// means writing one new class, nothing else in the app changes.
/// </summary>
public interface ILogger
{
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? exception = null);
}
