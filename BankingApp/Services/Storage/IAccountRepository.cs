using BankingApp.Models;

namespace BankingApp.Services.Storage;

/// <summary>
/// Abstraction over "where the account data lives". Today it's a JSON file;
/// the rest of the app only talks to this interface, so the storage could
/// be swapped for a database later without touching any business logic.
/// </summary>
public interface IAccountRepository
{
    Account Load();
    void Save(Account account);
}
