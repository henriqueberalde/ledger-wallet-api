namespace Wallet.Api.IntegrationTests.Support;

/// <summary>Global invariants of the accounts table that must hold after any test (BR-06, BR-04).</summary>
public static class AccountInvariants
{
    /// <summary>Exactly one account row carries this owner document, and its balance is the initial 0.0000.</summary>
    public static async Task AssertSingleEmptyAccountAsync(string connectionString, string ownerDocument, CancellationToken cancellationToken)
    {
        Assert.Equal(1, await AccountRows.CountByOwnerDocumentAsync(connectionString, ownerDocument, cancellationToken));
        Assert.Equal(["0.0000"], await AccountRows.BalancesByOwnerDocumentAsync(connectionString, ownerDocument, cancellationToken));
    }

    public static async Task AssertHoldAsync(string connectionString, CancellationToken cancellationToken)
    {
        Assert.Empty(await AccountRows.DuplicateOwnerDocumentsAsync(connectionString, cancellationToken));
        Assert.Equal(0, await AccountRows.NegativeBalanceCountAsync(connectionString, cancellationToken));
    }
}
