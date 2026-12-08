using System.Net;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Health;

public class LivenessTests(PostgreSqlContainerFixture database)
{
    private const string LivenessPath = "/health/live";
    private const string UnknownHealthPath = "/health/other";
    private const string HealthyBody = "Healthy";
    private const string PlainTextMediaType = "text/plain";

    [Fact]
    [Trait("Requirement", "FR-001")]
    [Trait("Requirement", "US1-AS1")]
    public async Task Live_returns_200_healthy_plain_text_when_the_database_is_reachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(LivenessPath, TestContext.Current.CancellationToken);

        await AssertHealthyPlainText(response);
    }

    [Fact]
    [Trait("Requirement", "FR-001")]
    [Trait("Requirement", "SC-002")]
    [Trait("Requirement", "US1-AS2")]
    public async Task Live_returns_200_healthy_plain_text_when_the_database_is_unreachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(LivenessPath, TestContext.Current.CancellationToken);

        await AssertHealthyPlainText(response);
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

    private static async Task AssertHealthyPlainText(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(PlainTextMediaType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HealthyBody, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
