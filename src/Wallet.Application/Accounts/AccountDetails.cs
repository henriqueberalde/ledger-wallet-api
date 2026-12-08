using Wallet.Domain.Accounts;

namespace Wallet.Application.Accounts;

public sealed record AccountDetails(Guid Id, string OwnerName, string OwnerDocument, decimal Balance, DateTimeOffset CreatedAt)
{
    public static AccountDetails From(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new AccountDetails(
            account.Id,
            account.OwnerName.Value,
            account.OwnerDocument.Value,
            account.Balance,
            account.CreatedAt);
    }
}
