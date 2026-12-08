namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// A syntactically valid connection string whose host never resolves (RFC 6761 reserves ".invalid").
/// </summary>
internal static class UnreachableDatabase
{
    public const string ConnectionString =
        "Host=db.invalid;Port=5432;Database=wallet;Username=wallet;Password=wallet;Timeout=5";
}
