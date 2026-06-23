using System.Globalization;
using System.Text.RegularExpressions;
using BankingApp.Models;
using BankingApp.Services.Logging;

namespace BankingApp.Services.Authentication;

/// <summary>
/// Validates card details and PIN against the loaded account.
/// On purpose, the messages handed back to the caller are generic
/// ("the data you entered is not valid") rather than saying exactly which
/// field was wrong - a real ATM would never tell an attacker whether the
/// card number or the CVC was the part that failed. The specific reason is
/// still logged internally so it's not lost for debugging.
/// </summary>
public class AuthenticationService
{
    private readonly ILogger _logger;
    private static readonly Regex CardNumberPattern = new(@"^\d{4}-\d{4}-\d{4}-\d{4}$", RegexOptions.Compiled);
    private static readonly Regex CvcPattern = new(@"^\d{3}$", RegexOptions.Compiled);
    private static readonly Regex PinPattern = new(@"^\d{4}$", RegexOptions.Compiled);

    public AuthenticationService(ILogger logger)
    {
        _logger = logger;
    }

    public bool ValidateCard(CardDetails entered, Account account)
    {
        if (!CardNumberPattern.IsMatch(entered.CardNumber))
        {
            _logger.Warn("Card validation failed: card number format invalid.");
            return false;
        }

        if (!CvcPattern.IsMatch(entered.Cvc))
        {
            _logger.Warn("Card validation failed: CVC format invalid.");
            return false;
        }

        if (!TryParseExpiration(entered.ExpirationDate, out var expiration))
        {
            _logger.Warn("Card validation failed: expiration date format invalid.");
            return false;
        }

        // A card is valid through the end of its printed month, e.g. 12/25
        // works until the last instant of December 2025.
        var endOfExpirationMonth = expiration.AddMonths(1).AddTicks(-1);
        if (endOfExpirationMonth < DateTime.Now)
        {
            _logger.Warn("Card validation failed: card is expired.");
            return false;
        }

        if (entered.CardNumber != account.CardDetails.CardNumber ||
            entered.Cvc != account.CardDetails.Cvc ||
            entered.ExpirationDate != account.CardDetails.ExpirationDate)
        {
            _logger.Warn("Card validation failed: details do not match the account on file.");
            return false;
        }

        return true;
    }

    public bool ValidatePin(string enteredPin, Account account)
    {
        if (!PinPattern.IsMatch(enteredPin))
        {
            _logger.Warn("PIN validation failed: PIN must be exactly 4 digits.");
            return false;
        }

        if (enteredPin != account.PinCode)
        {
            _logger.Warn("PIN validation failed: PIN does not match.");
            return false;
        }

        return true;
    }

    /// <summary>Parses "MM/yy" without throwing on bad input.</summary>
    private static bool TryParseExpiration(string expiration, out DateTime parsed)
    {
        return DateTime.TryParseExact(
            expiration,
            "MM/yy",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out parsed);
    }
}
