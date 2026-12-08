using System.Net;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Health;

public class LivenessTests(PostgreSqlContainerFixture database)
{
    private const string UnknownHealthPath = "/health/other";

    [Fact]
    [Trait("Requirement", "FR-001")]
    [Trait("Requirement", "US1-AS1")]
    public async Task Live_returns_200_healthy_plain_text_when_the_database_is_reachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(HealthContract.LivenessPath, TestContext.Current.CancellationToken);

        await HealthResponseAssert.PlainTextAsync(response, HttpStatusCode.OK, HealthContract.HealthyBody);
    }

    [Fact]
    [Trait("Requirement", "FR-001")]
    [Trait("Requirement", "SC-002")]
    [Trait("Requirement", "US1-AS2")]
    public async Task Live_returns_200_healthy_plain_text_when_the_database_is_unreachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(HealthContract.LivenessPath, TestContext.Current.CancellationToken);

        await HealthResponseAssert.PlainTextAsync(response, HttpStatusCode.OK, HealthContract.HealthyBody);
    }

    [Fact]
    [Trait("Requirement", "FR-001")]
    [Trait("Requirement", "Edge-Case-UnknownHealthPath")]
    public async Task Unknown_health_path_returns_404()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(UnknownHealthPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
