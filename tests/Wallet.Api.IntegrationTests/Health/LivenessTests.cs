using System.Net;
using Wallet.Api.IntegrationTests.Support;
using Xunit;

namespace Wallet.Api.IntegrationTests.Health;

public sealed class LivenessTests(PostgreSqlContainerFixture database)
{
    private const string LivenessPath = "/health/live";

    [Fact]
    public async Task Live_WithReachableDatabase_ReturnsHealthyPlainText_US1_AS1_FR001()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(LivenessPath, TestContext.Current.CancellationToken);

        await AssertHealthyPlainText(response);
    }

    [Fact]
    public async Task Live_WithUnreachableDatabase_ReturnsHealthyPlainText_US1_AS2_SC002()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(LivenessPath, TestContext.Current.CancellationToken);

        await AssertHealthyPlainText(response);
    }

    [Fact]
    public async Task Other_HealthPath_ReturnsNotFound_EdgeCase()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/other", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task AssertHealthyPlainText(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
