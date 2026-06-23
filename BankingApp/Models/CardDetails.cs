namespace BankingApp.Models;

/// <summary>
/// The three pieces of information printed on the card that the ATM asks
/// the user to type in before it will even look at the PIN.
/// </summary>
public class CardDetails
{
    public string CardNumber { get; set; } = string.Empty;

    /// <summary>Format "MM/yy", matching the example in the assignment (e.g. "12/25").</summary>
    public string ExpirationDate { get; set; } = string.Empty;

    public string Cvc { get; set; } = string.Empty;
}
