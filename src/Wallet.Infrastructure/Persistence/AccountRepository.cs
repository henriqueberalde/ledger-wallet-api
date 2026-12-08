using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Application.Accounts;
using Wallet.Domain.Accounts;
using Wallet.Infrastructure.Persistence.Configurations;

namespace Wallet.Infrastructure.Persistence;

public sealed class AccountRepository(WalletDbContext context) : IAccountRepository
{
    public async Task AddAsync(Account account, CancellationToken cancellationToken)
    {
        context.Accounts.Add(account);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsOwnerDocumentViolation(exception))
        {
            throw new AccountAlreadyExistsException(exception);
        }
    }

    public Task<Account?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancellationToken);

    private static bool IsOwnerDocumentViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: AccountConfiguration.OwnerDocumentUniqueIndexName,
        };
}
