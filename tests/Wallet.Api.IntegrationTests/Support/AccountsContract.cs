namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// The documented accounts contract, spelled out literally on purpose: tests must not reference the
/// production constants, so that renaming a route, code or field in src breaks them.
/// </summary>
public static class AccountsContract
{
    public const string AccountsPath = "/api/v1/accounts";

    public const string ValidationError = "VALIDATION_ERROR";
    public const string AccountNotFound = "ACCOUNT_NOT_FOUND";
    public const string AccountAlreadyExists = "ACCOUNT_ALREADY_EXISTS";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string InternalError = "INTERNAL_ERROR";

    public const string OwnerNameField = "ownerName";
    public const string OwnerDocumentField = "ownerDocument";
    public const string BodyField = "body";

    public const string JsonMediaType = "application/json";
    public const string ProblemJsonMediaType = "application/problem+json";
}
