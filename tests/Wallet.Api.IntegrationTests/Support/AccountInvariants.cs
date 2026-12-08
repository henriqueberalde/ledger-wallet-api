namespace Wallet.Api.IntegrationTests.Support;

/// <summary>Global invariants of the accounts table that must hold after any test (BR-06, BR-04).</summary>
public static class AccountInvariants
{
    public static async Task AssertHoldAsync(string connectionString, CancellationToken cancellationToken)
    {
        Assert.Empty(await AccountRows.DuplicateOwnerDocumentsAsync(connectionString, cancellationToken));
        Assert.Equal(0, await AccountRows.NegativeBalanceCountAsync(connectionString, cancellationToken));
    }
}
