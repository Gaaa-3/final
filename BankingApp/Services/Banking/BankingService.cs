using System.Text.RegularExpressions;
using BankingApp.Exceptions;
using BankingApp.Models;
using BankingApp.Services.Logging;
using BankingApp.Services.Storage;

namespace BankingApp.Services.Banking;

/// <summary>
/// All the operations available once the user is past the PIN screen.
/// Every method here: validates input, applies the change in memory,
/// appends a Transaction, then saves through the repository. Throwing
/// BankingException (or a subclass) is how a method reports an "expected"
/// problem like insufficient funds - the UI layer is the only place that
/// decides how to display that to the user.
/// </summary>
public class BankingService
{
    private readonly Account _account;
    private readonly IAccountRepository _repository;
    private readonly ExchangeRateService _exchangeRateService;
    private readonly ILogger _logger;
    private static readonly Regex PinPattern = new(@"^\d{4}$", RegexOptions.Compiled);

    public BankingService(
        Account account,
        IAccountRepository repository,
        ExchangeRateService exchangeRateService,
        ILogger logger)
    {
        _account = account;
        _repository = repository;
        _exchangeRateService = exchangeRateService;
        _logger = logger;
    }

    public string AccountHolderName => _account.FullName;

    public IReadOnlyDictionary<Currency, decimal> GetAllBalances() => _account.Balances;

    /// <summary>Records that a balance check happened, matching the assignment's sample history.</summary>
    public void RecordBalanceInquiry()
    {
        AddTransactionAndSave(TransactionType.BalanceInquiry, Currency.GEL, 0m, note: null);
        _logger.Info("Balance inquiry performed.");
    }

    public List<Transaction> GetLastTransactions(int count) =>
        _account.TransactionHistory
            .OrderByDescending(t => t.TransactionDate)
            .Take(count)
            .ToList();

    public void Deposit(Currency currency, decimal amount)
    {
        EnsurePositiveAmount(amount);

        _account.Balances[currency] += amount;
        AddTransactionAndSave(TransactionType.Deposit, currency, amount, note: null);
        _logger.Info($"Deposited {amount:N2} {currency}. New balance: {_account.Balances[currency]:N2} {currency}.");
    }

    public void Withdraw(Currency currency, decimal amount)
    {
        EnsurePositiveAmount(amount);

        if (amount > _account.Balances[currency])
        {
            _logger.Warn($"Withdrawal of {amount:N2} {currency} rejected: insufficient funds.");
            throw new InsufficientFundsException(
                $"Insufficient funds. Your {currency} balance is {_account.Balances[currency]:N2}.");
        }

        _account.Balances[currency] -= amount;
        AddTransactionAndSave(TransactionType.Withdraw, currency, amount, note: null);
        _logger.Info($"Withdrew {amount:N2} {currency}. New balance: {_account.Balances[currency]:N2} {currency}.");
    }

    public void ChangePin(string newPin, string confirmPin)
    {
        if (!PinPattern.IsMatch(newPin))
        {
            throw new BankingException("PIN must be exactly 4 digits.");
        }

        if (newPin != confirmPin)
        {
            throw new BankingException("PIN confirmation did not match. PIN was not changed.");
        }

        _account.PinCode = newPin;
        AddTransactionAndSave(TransactionType.ChangePin, Currency.GEL, 0m, note: null);
        _logger.Info("PIN changed successfully.");
    }

    public decimal ConvertCurrency(Currency from, Currency to, decimal amount)
    {
        EnsurePositiveAmount(amount);

        if (from == to)
        {
            throw new BankingException("Source and target currency must be different.");
        }

        if (amount > _account.Balances[from])
        {
            _logger.Warn($"Currency conversion of {amount:N2} {from} rejected: insufficient funds.");
            throw new InsufficientFundsException(
                $"Insufficient funds. Your {from} balance is {_account.Balances[from]:N2}.");
        }

        var converted = _exchangeRateService.Convert(amount, from, to);
        var rate = _exchangeRateService.GetRate(from, to);

        _account.Balances[from] -= amount;
        _account.Balances[to] += converted;

        AddTransactionAndSave(
            TransactionType.CurrencyConversion,
            from,
            amount,
            note: $"converted to {converted:N2} {to} at rate {rate:N4}");

        _logger.Info($"Converted {amount:N2} {from} to {converted:N2} {to} (rate {rate:N4}).");
        return converted;
    }

    private void EnsurePositiveAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new InvalidAmountException("Amount must be greater than zero.");
        }
    }

    private void AddTransactionAndSave(TransactionType type, Currency currency, decimal amount, string? note)
    {
        _account.TransactionHistory.Add(new Transaction
        {
            TransactionDate = DateTime.Now,
            TransactionType = type,
            Currency = currency,
            Amount = amount,
            Note = note
        });

        _repository.Save(_account);
    }
}
