using Microsoft.Extensions.Logging;
using Wallet.Domain.Accounts;

namespace Wallet.Application.Accounts;

public sealed class CreateAccountHandler(
    IAccountRepository accounts,
    TimeProvider timeProvider,
    ILogger<CreateAccountHandler> logger)
{
    public async Task<AccountDetails> HandleAsync(CreateAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var account = Account.Open(command.OwnerName, command.OwnerDocument, timeProvider.GetUtcNow());
        await accounts.AddAsync(account, cancellationToken);

        logger.LogInformation("Account {AccountId} created", account.Id);
        return AccountDetails.From(account);
    }
}
