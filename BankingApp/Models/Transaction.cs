namespace BankingApp.Models;

/// <summary>
/// A single entry in the account's history. One transaction always touches
/// exactly one currency, so unlike the sample JSON in the assignment (which
/// had separate amountGEL/amountUSD/amountEUR fields, mostly zero) we just
/// store which currency was involved - simpler model, same information.
/// </summary>
public class Transaction
{
    public DateTime TransactionDate { get; set; }
    public TransactionType TransactionType { get; set; }
    public Currency Currency { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Optional human-readable extra detail, e.g. the exchange rate used.</summary>
    public string? Note { get; set; }

    public override string ToString()
    {
        var note = string.IsNullOrWhiteSpace(Note) ? string.Empty : $" ({Note})";
        return $"{TransactionDate:yyyy-MM-dd HH:mm:ss}  {TransactionType,-18} {Amount,10:N2} {Currency}{note}";
    }
}
