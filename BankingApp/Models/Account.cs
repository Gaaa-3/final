using System.Text.Json.Serialization;

namespace BankingApp.Models;

/// <summary>
/// The whole record that lives in the JSON file: the card holder, their
/// card/PIN, their balances in every supported currency, and their history.
/// </summary>
public class Account
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public CardDetails CardDetails { get; set; } = new();
    public string PinCode { get; set; } = string.Empty;

    public Dictionary<Currency, decimal> Balances { get; set; } = new()
    {
        [Currency.GEL] = 0,
        [Currency.USD] = 0,
        [Currency.EUR] = 0
    };

    public List<Transaction> TransactionHistory { get; set; } = new();

    [JsonIgnore]
    public string FullName => $"{FirstName} {LastName}";
}
