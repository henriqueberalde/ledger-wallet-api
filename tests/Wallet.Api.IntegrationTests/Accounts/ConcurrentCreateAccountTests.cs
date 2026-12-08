using System.Net;
using System.Text;
using System.Text.Json;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Accounts;

public class ConcurrentCreateAccountTests(PostgreSqlContainerFixture database)
{
    private const int Rounds = 5;
    private const int ParallelRequests = 10;

    [Fact]
    [Trait("Requirement", "US2-AS2")]
    [Trait("Requirement", "FR-008")]
    [Trait("Requirement", "SC-002")]
    [Trait("Requirement", "Edge-Case-ConcurrentDuplicate")]
    public async Task Parallel_creates_with_the_same_cpf_yield_exactly_one_201_and_the_rest_409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        for (var round = 0; round < Rounds; round++)
        {
            var cpf = TestCpf.Next();
            var requests = Enumerable.Range(0, ParallelRequests).Select(_ => (TestOwnerName.Next(), cpf)).ToList();

            var responses = await PostTogetherAsync(client, requests);

            try
            {
                var created = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
                var conflicts = responses.Where(r => r.StatusCode == HttpStatusCode.Conflict).ToList();
                Assert.Single(created);
                Assert.Equal(ParallelRequests - 1, conflicts.Count);
                Assert.Equal(ParallelRequests, created.Count + conflicts.Count);
                foreach (var conflict in conflicts)
                {
                    await ProblemDetailsAssert.AssertAsync(conflict, HttpStatusCode.Conflict, AccountsContract.AccountAlreadyExists);
                }
            }
            finally
            {
                responses.ForEach(r => r.Dispose());
            }

            Assert.Equal(1, await AccountRows.CountByOwnerDocumentAsync(database.ConnectionString, cpf, cancellationToken));
            Assert.Equal(["0.0000"], await AccountRows.BalancesByOwnerDocumentAsync(database.ConnectionString, cpf, cancellationToken));
            await AccountInvariants.AssertHoldAsync(database.ConnectionString, cancellationToken);
        }
    }

    [Fact]
    [Trait("Requirement", "US2-AS2")]
    [Trait("Requirement", "FR-008")]
    [Trait("Requirement", "SC-005")]
    public async Task Parallel_creates_with_distinct_cpfs_all_return_201()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();
        var requests = Enumerable.Range(0, ParallelRequests).Select(_ => (TestOwnerName.Next(), TestCpf.Next())).ToList();

        var responses = await PostTogetherAsync(client, requests);

        try
        {
            Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        }
        finally
        {
            responses.ForEach(r => r.Dispose());
        }

        foreach (var (_, cpf) in requests)
        {
            Assert.Equal(1, await AccountRows.CountByOwnerDocumentAsync(database.ConnectionString, cpf, cancellationToken));
            Assert.Equal(["0.0000"], await AccountRows.BalancesByOwnerDocumentAsync(database.ConnectionString, cpf, cancellationToken));
        }

        await AccountInvariants.AssertHoldAsync(database.ConnectionString, cancellationToken);
    }

    /// <summary>Builds every request task first, then releases them all through one gate.</summary>
    private static async Task<List<HttpResponseMessage>> PostTogetherAsync(
        HttpClient client,
        IReadOnlyList<(string OwnerName, string OwnerDocument)> requests)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = requests
            .Select(request => Task.Run(async () =>
            {
                await gate.Task;
                var payload = JsonSerializer.Serialize(new { ownerName = request.OwnerName, ownerDocument = request.OwnerDocument });
                using var content = new StringContent(payload, Encoding.UTF8, AccountsContract.JsonMediaType);
                return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
            }))
            .ToList();

        gate.SetResult();
        return [.. await Task.WhenAll(tasks)];
    }
}
