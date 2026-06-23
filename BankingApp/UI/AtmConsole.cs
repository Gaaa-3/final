using BankingApp.Exceptions;
using BankingApp.Models;
using BankingApp.Services.Authentication;
using BankingApp.Services.Banking;
using BankingApp.Services.Logging;
using BankingApp.Services.Storage;

namespace BankingApp.UI;

/// <summary>
/// Drives the whole console experience: card entry, PIN entry, the main
/// menu, and reading back to the menu after every action. This is the only
/// class that talks to Console.* directly - everything else just returns
/// values or throws BankingException, which keeps the business logic
/// testable independently of the console.
/// </summary>
public class AtmConsole
{
    private const int MaxCardAttempts = 3;
    private const int MaxPinAttempts = 3;

    private readonly IAccountRepository _repository;
    private readonly AuthenticationService _authService;
    private readonly ExchangeRateService _exchangeRateService;
    private readonly ILogger _logger;

    public AtmConsole(
        IAccountRepository repository,
        AuthenticationService authService,
        ExchangeRateService exchangeRateService,
        ILogger logger)
    {
        _repository = repository;
        _authService = authService;
        _exchangeRateService = exchangeRateService;
        _logger = logger;
    }

    /// <summary>
    /// Console.ReadLine() returns null when the input stream has been
    /// closed (e.g. piped input ran out, or stdin was redirected from a
    /// now-exhausted file). Without this, every "while (true) { ... read
    /// ... }" loop below would spin forever re-reading null. This
    /// exception turns that edge case into a clean, single exit path
    /// instead of a silent infinite loop.
    /// </summary>
    private sealed class EndOfInputException : Exception { }

    private static string ReadLine()
    {
        return Console.ReadLine() ?? throw new EndOfInputException();
    }

    /// <summary>
    /// Public entry point. Wraps everything in a catch-all so that no
    /// matter what goes wrong anywhere in the app, the user sees a plain
    /// message instead of a raw stack trace.
    /// </summary>
    public void Run()
    {
        try
        {
            RunSessionLoop();
        }
        catch (EndOfInputException)
        {
            _logger.Info("Input stream closed; session ended.");
            Console.WriteLine();
            Console.WriteLine("Input stream closed. Goodbye!");
        }
        catch (Exception ex)
        {
            _logger.Error("Unhandled exception reached the top level.", ex);
            Console.WriteLine();
            Console.WriteLine("An unexpected error occurred and the application must close.");
        }
    }

    private void RunSessionLoop()
    {
        Console.WriteLine("====================================");
        Console.WriteLine("      ATM Simulator");
        Console.WriteLine("====================================");

        while (true)
        {
            var account = _repository.Load();

            if (!Authenticate(account))
            {
                Console.WriteLine();
                Console.WriteLine("Too many failed attempts. Your card has been retained for your security.");
                return;
            }

            var banking = new BankingService(account, _repository, _exchangeRateService, _logger);
            Console.WriteLine();
            Console.WriteLine($"Hello {banking.AccountHolderName}!");
            RunMainMenu(banking);

            Console.WriteLine();
            Console.Write("Press Enter to remove card, or type R then Enter for another session: ");
            var again = (ReadLine()).Trim();
            if (!string.Equals(again, "R", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
            Console.WriteLine();
        }

        Console.WriteLine("Thank you for using the ATM. Goodbye!");
    }

    /// <summary>
    /// Card entry, then PIN entry, each with its own bounded number of
    /// retries (the assignment's diagram loops back on bad input; real ATMs
    /// - and this one - eventually give up and end the session instead of
    /// looping forever).
    /// </summary>
    private bool Authenticate(Account account)
    {
        for (var cardAttempt = 1; cardAttempt <= MaxCardAttempts; cardAttempt++)
        {
            var card = ReadCardDetails();

            if (!_authService.ValidateCard(card, account))
            {
                var remaining = MaxCardAttempts - cardAttempt;
                Console.WriteLine(remaining > 0
                    ? $"Please provide correct data. ({remaining} attempt(s) left)"
                    : "Please provide correct data.");
                continue;
            }

            for (var pinAttempt = 1; pinAttempt <= MaxPinAttempts; pinAttempt++)
            {
                var pin = ReadPin();

                if (_authService.ValidatePin(pin, account))
                {
                    return true;
                }

                var remaining = MaxPinAttempts - pinAttempt;
                Console.WriteLine(remaining > 0
                    ? $"Please provide correct PIN. ({remaining} attempt(s) left)"
                    : "Please provide correct PIN.");
            }

            // PIN attempts exhausted - per spec this ends the session entirely.
            return false;
        }

        return false;
    }

    private static CardDetails ReadCardDetails()
    {
        Console.WriteLine();
        Console.WriteLine("Enter Card Details:");
        Console.Write("  Card Number (xxxx-xxxx-xxxx-xxxx): ");
        var cardNumber = ReadLine();
        Console.Write("  CVC (3 digits): ");
        var cvc = ReadLine();
        Console.Write("  Expiration Date (MM/yy): ");
        var expiration = ReadLine();

        return new CardDetails
        {
            CardNumber = cardNumber.Trim(),
            Cvc = cvc.Trim(),
            ExpirationDate = expiration.Trim()
        };
    }

    private static string ReadPin()
    {
        Console.Write("Enter PIN: ");
        return (ReadLine()).Trim();
    }

    private void RunMainMenu(BankingService banking)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("Please choose an option:");
            Console.WriteLine("  1. Check balance");
            Console.WriteLine("  2. Withdraw money");
            Console.WriteLine("  3. Last 5 transactions");
            Console.WriteLine("  4. Deposit money");
            Console.WriteLine("  5. Change PIN");
            Console.WriteLine("  6. Convert currency");
            Console.WriteLine("  0. Log out");
            Console.Write("> ");

            if (!int.TryParse(ReadLine(), out var choice))
            {
                Console.WriteLine("Please enter a number between 0 and 6.");
                continue;
            }

            if (choice == 0)
            {
                Console.WriteLine("Logging out...");
                return;
            }

            try
            {
                switch (choice)
                {
                    case 1:
                        ShowBalance(banking);
                        break;
                    case 2:
                        Withdraw(banking);
                        break;
                    case 3:
                        ShowLastTransactions(banking);
                        break;
                    case 4:
                        Deposit(banking);
                        break;
                    case 5:
                        ChangePin(banking);
                        break;
                    case 6:
                        ConvertCurrency(banking);
                        break;
                    default:
                        Console.WriteLine("Please enter a number between 0 and 6.");
                        break;
                }
            }
            catch (BankingException ex)
            {
                // Expected, user-facing failure (bad amount, insufficient
                // funds, mismatched PIN confirmation, ...). Never a crash.
                Console.WriteLine($"  -> {ex.Message}");
            }
            catch (EndOfInputException)
            {
                // Not a real error - the input stream closed mid-operation.
                // Let it propagate up to Run(), which reports it cleanly
                // and exits, instead of being logged as "unexpected".
                throw;
            }
            catch (Exception ex)
            {
                // Anything we did not anticipate: log full detail for
                // developers, show a safe generic message to the user, and
                // - just like every other path here - return to the menu.
                _logger.Error("Unexpected error while processing a menu option.", ex);
                Console.WriteLine("  -> Something went wrong processing that request. Please try again.");
            }
        }
    }

    private static void ShowBalance(BankingService banking)
    {
        banking.RecordBalanceInquiry();
        Console.WriteLine();
        Console.WriteLine("Amount is:");
        foreach (var (currency, balance) in banking.GetAllBalances())
        {
            Console.WriteLine($"  {currency}: {balance:N2}");
        }
    }

    private static void Withdraw(BankingService banking)
    {
        var currency = ReadCurrency("Withdraw from which currency");
        var amount = ReadAmount("Amount to withdraw");
        banking.Withdraw(currency, amount);
        Console.WriteLine($"  -> Withdrew {amount:N2} {currency}. New balance: {banking.GetAllBalances()[currency]:N2} {currency}.");
    }

    private static void Deposit(BankingService banking)
    {
        var currency = ReadCurrency("Deposit into which currency");
        var amount = ReadAmount("Amount to deposit");
        banking.Deposit(currency, amount);
        Console.WriteLine($"  -> Deposited {amount:N2} {currency}. New balance: {banking.GetAllBalances()[currency]:N2} {currency}.");
    }

    private static void ShowLastTransactions(BankingService banking)
    {
        var transactions = banking.GetLastTransactions(5);
        Console.WriteLine();

        if (transactions.Count == 0)
        {
            Console.WriteLine("No transactions yet.");
            return;
        }

        Console.WriteLine("Last 5 transactions:");
        foreach (var transaction in transactions)
        {
            Console.WriteLine("  " + transaction);
        }
    }

    private static void ChangePin(BankingService banking)
    {
        Console.Write("New PIN (4 digits): ");
        var newPin = (ReadLine()).Trim();
        Console.Write("Confirm new PIN: ");
        var confirmPin = (ReadLine()).Trim();

        banking.ChangePin(newPin, confirmPin);
        Console.WriteLine("  -> PIN changed successfully.");
    }

    private static void ConvertCurrency(BankingService banking)
    {
        var from = ReadCurrency("Convert from");
        var to = ReadCurrency("Convert to");
        var amount = ReadAmount("Amount to convert");

        var converted = banking.ConvertCurrency(from, to, amount);
        Console.WriteLine($"  -> Converted {amount:N2} {from} into {converted:N2} {to}.");
    }

    private static Currency ReadCurrency(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (GEL/USD/EUR): ");
            var input = (ReadLine()).Trim().ToUpperInvariant();

            if (Enum.TryParse<Currency>(input, out var currency))
            {
                return currency;
            }

            Console.WriteLine("Please enter GEL, USD, or EUR.");
        }
    }

    private static decimal ReadAmount(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var input = ReadLine();

            if (decimal.TryParse(input, out var amount))
            {
                return amount;
            }

            Console.WriteLine("Please enter a valid number.");
        }
    }
}
