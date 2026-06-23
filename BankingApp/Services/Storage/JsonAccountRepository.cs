using System.Text.Json;
using System.Text.Json.Serialization;
using BankingApp.Models;
using BankingApp.Services.Logging;

namespace BankingApp.Services.Storage;

/// <summary>
/// Reads and writes the single Account record to a JSON file on disk, as
/// required by the assignment. Designed so a corrupt or missing file can
/// never crash the app: both cases fall back to a fresh, working account.
/// </summary>
public class JsonAccountRepository : IAccountRepository
{
    private readonly string _filePath;
    private readonly ILogger _logger;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonAccountRepository(string filePath, ILogger logger)
    {
        _filePath = filePath;
        _logger = logger;

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public Account Load()
    {
        if (!File.Exists(_filePath))
        {
            _logger.Info($"No data file at '{_filePath}' yet - creating a default demo account.");
            var defaultAccount = CreateDefaultAccount();
            Save(defaultAccount);
            return defaultAccount;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var account = JsonSerializer.Deserialize<Account>(json, SerializerOptions);

            if (account is null)
            {
                throw new JsonException("File deserialized to null.");
            }

            return account;
        }
        catch (Exception ex)
        {
            // A corrupt JSON file should never crash the ATM. We log it,
            // quarantine the bad file so nothing is silently lost, and
            // start fresh so the application keeps working.
            _logger.Error("Account data file was corrupt or unreadable - starting from a fresh account.", ex);

            try
            {
                var backupPath = _filePath + $".corrupt-{DateTime.Now:yyyyMMddHHmmss}.bak";
                File.Copy(_filePath, backupPath, overwrite: true);
                _logger.Warn($"Corrupt file backed up to '{backupPath}'.");
            }
            catch (Exception backupEx)
            {
                _logger.Error("Could not back up the corrupt data file.", backupEx);
            }

            var defaultAccount = CreateDefaultAccount();
            Save(defaultAccount);
            return defaultAccount;
        }
    }

    public void Save(Account account)
    {
        try
        {
            var json = JsonSerializer.Serialize(account, SerializerOptions);

            // Write to a temp file first, then atomically replace the real
            // file. This avoids ending up with a half-written, corrupt JSON
            // file if the app is killed mid-save.
            var tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, json);

            if (File.Exists(_filePath))
            {
                File.Replace(tempPath, _filePath, destinationBackupFileName: null);
            }
            else
            {
                File.Move(tempPath, _filePath);
            }
        }
        catch (Exception ex)
        {
            // Saving failed (e.g. disk full, permissions). We log it but do
            // not let it bubble up as an unhandled exception - the user's
            // in-memory session can continue even if this particular save
            // did not make it to disk.
            _logger.Error("Failed to save account data to disk.", ex);
        }
    }

    /// <summary>
    /// Seed data matching the example in the assignment, so the app is
    /// immediately testable with card 1234-5678-9012-3456, CVC 123, PIN 1234.
    /// The expiration date is computed 3 years out from today (instead of
    /// the assignment's hardcoded "12/25", which is already in the past)
    /// so the demo card actually passes validation whenever this runs.
    /// </summary>
    private static Account CreateDefaultAccount() => new()
    {
        FirstName = "John",
        LastName = "Doe",
        CardDetails = new CardDetails
        {
            CardNumber = "1234-5678-9012-3456",
            ExpirationDate = DateTime.Now.AddYears(3).ToString("MM/yy"),
            Cvc = "123"
        },
        PinCode = "1234",
        Balances = new Dictionary<Currency, decimal>
        {
            [Currency.GEL] = 100m,
            [Currency.USD] = 0m,
            [Currency.EUR] = 0m
        },
        TransactionHistory = new List<Transaction>()
    };
}
