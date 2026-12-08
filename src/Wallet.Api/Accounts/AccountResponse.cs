using System.ComponentModel.DataAnnotations;
using Wallet.Application.Accounts;

namespace Wallet.Api.Accounts;

public sealed record AccountResponse(
    [property: Required] Guid Id,
    [property: Required] string OwnerName,
    [property: Required] string OwnerDocument,
    [property: Required] decimal Balance,
    [property: Required] DateTimeOffset CreatedAt)
{
    public static AccountResponse From(AccountDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        return new AccountResponse(details.Id, details.OwnerName, details.OwnerDocument, details.Balance, details.CreatedAt);
    }
}
