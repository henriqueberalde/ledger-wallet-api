namespace Wallet.Domain.Accounts;

public sealed class AccountNotFoundException()
    : Exception("No account exists with the given identifier.");
