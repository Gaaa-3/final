using BankingApp.Models;

namespace BankingApp.Services.Banking;

/// <summary>
/// Converts between currencies using fixed example rates. In a real system
/// these would come from a live feed or configuration file; here they are
/// constants so the project has zero external dependencies and works
/// completely offline, which is also why they are kept in one small class -
/// swapping this for a "real" rate source later touches nothing else.
/// </summary>
public class ExchangeRateService
{
    // Example fixed rates: how many GEL one unit of the currency is worth.
    private static readonly Dictionary<Currency, decimal> RatesToGel = new()
    {
        [Currency.GEL] = 1.00m,
        [Currency.USD] = 2.70m,
        [Currency.EUR] = 2.90m
    };

    public decimal Convert(decimal amount, Currency from, Currency to)
    {
        if (from == to)
        {
            return amount;
        }

        var amountInGel = amount * RatesToGel[from];
        var converted = amountInGel / RatesToGel[to];
        return Math.Round(converted, 2, MidpointRounding.AwayFromZero);
    }

    public decimal GetRate(Currency from, Currency to) => Convert(1m, from, to);
}
