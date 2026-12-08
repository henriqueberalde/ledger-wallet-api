namespace Wallet.Domain.Accounts;

public sealed class AccountNotFoundException(Guid accountId)
    : Exception("No account exists with the given identifier.")
{
    public Guid AccountId { get; } = accountId;
}
