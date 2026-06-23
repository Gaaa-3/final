namespace BankingApp.Exceptions;

/// <summary>Thrown when a withdrawal or conversion asks for more than the account holds.</summary>
public class InsufficientFundsException : BankingException
{
    public InsufficientFundsException(string message) : base(message) { }
}
