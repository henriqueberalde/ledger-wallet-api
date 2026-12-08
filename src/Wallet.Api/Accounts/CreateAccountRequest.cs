using System.ComponentModel.DataAnnotations;
using Wallet.Application.Accounts;

namespace Wallet.Api.Accounts;

public sealed record CreateAccountRequest(
    [property: Required] string? OwnerName,
    [property: Required] string? OwnerDocument)
{
    public CreateAccountCommand ToCommand() => new(OwnerName, OwnerDocument);
}
