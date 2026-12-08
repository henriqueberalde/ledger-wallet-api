namespace Wallet.Domain.Accounts;

public sealed class AccountAlreadyExistsException : Exception
{
    private const string GenericMessage = "An account already exists for this owner document.";

    public AccountAlreadyExistsException(Exception innerException)
        : base(GenericMessage, innerException)
    {
    }
}
