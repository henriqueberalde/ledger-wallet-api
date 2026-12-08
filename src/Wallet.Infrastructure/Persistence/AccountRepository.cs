using Wallet.Application.Accounts;
using Wallet.Domain.Accounts;

namespace Wallet.Infrastructure.Persistence;

public sealed class AccountRepository(WalletDbContext context) : IAccountRepository
{
    public async Task AddAsync(Account account, CancellationToken cancellationToken)
    {
        context.Accounts.Add(account);
        await context.SaveChangesAsync(cancellationToken);
    }
}
