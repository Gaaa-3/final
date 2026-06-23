namespace BankingApp.Models;

/// <summary>
/// Every kind of operation that gets written into the transaction history.
/// "ViewLastTransactions" is intentionally not here - just looking at history
/// is not itself a transaction, so it does not create new history entries.
/// </summary>
public enum TransactionType
{
    Deposit,
    Withdraw,
    BalanceInquiry,
    ChangePin,
    CurrencyConversion
}
