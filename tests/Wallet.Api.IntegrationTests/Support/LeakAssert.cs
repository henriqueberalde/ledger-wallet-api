namespace Wallet.Api.IntegrationTests.Support;

public static class LeakAssert
{
    /// <summary>Asserts that the body contains none of the fragments (ordinal comparison).</summary>
    public static void DoesNotContainAny(string body, IEnumerable<string> forbiddenFragments)
    {
        foreach (var fragment in forbiddenFragments)
        {
            Assert.DoesNotContain(fragment, body, StringComparison.Ordinal);
        }
    }
}
