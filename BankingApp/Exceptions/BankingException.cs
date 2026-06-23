namespace BankingApp.Exceptions;

/// <summary>
/// Base type for every "expected" failure inside the banking logic
/// (bad input, not enough money, etc). The UI layer catches this single
/// type and shows ex.Message to the user instead of a stack trace - it
/// never needs to know about every specific subclass.
/// </summary>
public class BankingException : Exception
{
    public BankingException(string message) : base(message) { }
}
