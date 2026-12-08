namespace Wallet.Application.Accounts;

public sealed record CreateAccountCommand(string? OwnerName, string? OwnerDocument);
