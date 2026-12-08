namespace Wallet.Domain.Common;

public sealed record ValidationFailure(string Field, string Message);
