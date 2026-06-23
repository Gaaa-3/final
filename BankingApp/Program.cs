using BankingApp.Services.Authentication;
using BankingApp.Services.Banking;
using BankingApp.Services.Logging;
using BankingApp.Services.Storage;
using BankingApp.UI;

// Composition root: this is the one place that knows about every concrete
// class. Everything else only depends on interfaces (ILogger,
// IAccountRepository) or is wired in here, so swapping an implementation
// later (e.g. FileLogger -> Serilog, JSON file -> database) only means
// changing one or two lines below.

// Use the current working directory so writes go to the project's
// Data/account.json (visible in your source folder) when you run
// `dotnet run` from the project directory. Fall back to the binary
// location if account.json doesn't exist next to the CWD.
var cwd = Directory.GetCurrentDirectory();
var baseDirectory = File.Exists(Path.Combine(cwd, "Data", "account.json"))
    ? cwd
    : AppContext.BaseDirectory;
var dataFilePath = Path.Combine(baseDirectory, "Data", "account.json");
var logFilePath = Path.Combine(baseDirectory, "Data", "logs", "app.log");

try
{
    ILogger logger = new FileLogger(logFilePath);
    IAccountRepository repository = new JsonAccountRepository(dataFilePath, logger);
    var authService = new AuthenticationService(logger);
    var exchangeRateService = new ExchangeRateService();

    var atm = new AtmConsole(repository, authService, exchangeRateService, logger);
    atm.Run();
}
catch (Exception ex)
{
    // If even the setup above fails (e.g. cannot create the Data folder),
    // this is the absolute last line of defense before the OS would show a
    // raw .NET crash dialog/stack trace.
    Console.WriteLine("The application could not start. Please contact support.");
    Console.WriteLine($"Detail: {ex.Message}");
}
