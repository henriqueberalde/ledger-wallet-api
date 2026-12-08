namespace Wallet.Api.IntegrationTests.Support;

public static class UnreachableDatabase
{
    // RFC 6761 reserves the ".invalid" TLD, so this host never resolves.
    public const string ConnectionString =
        "Host=db.invalid;Port=5432;Database=wallet;Username=wallet;Password=wallet;Timeout=5";
}
