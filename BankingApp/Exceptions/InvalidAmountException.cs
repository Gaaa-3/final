namespace BankingApp.Exceptions;

/// <summary>Thrown when an amount is zero, negative, or otherwise not usable.</summary>
public class InvalidAmountException : BankingException
{
    public InvalidAmountException(string message) : base(message) { }
}
