using Wallet.Domain.Accounts;

namespace Wallet.Application.Accounts;

public sealed class GetAccountHandler(IAccountRepository accounts)
{
    public async Task<AccountDetails> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdAsync(id, cancellationToken)
            ?? throw new AccountNotFoundException(id);
        return AccountDetails.From(account);
    }
}
