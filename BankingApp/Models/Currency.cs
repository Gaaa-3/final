namespace BankingApp.Models;

/// <summary>
/// Currencies supported by the simulated ATM.
/// Stored as a string in JSON (see Program.cs JsonSerializerOptions) so the
/// data file stays human-readable, e.g. "GEL" instead of "0".
/// </summary>
public enum Currency
{
    GEL,
    USD,
    EUR
}
