using System.Net;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Health;

public class ReadinessTests(PostgreSqlContainerFixture database)
{
    private const string ReadinessPath = "/health/ready";
    private const string HealthyBody = "Healthy";
    private const string UnhealthyBody = "Unhealthy";
    private const string PlainTextMediaType = "text/plain";

    private static readonly string[] ForbiddenBodyFragments = ["db.invalid", "Host=", "Npgsql", "Exception"];

    [Fact]
    [Trait("Requirement", "FR-002")]
    [Trait("Requirement", "FR-007")]
    [Trait("Requirement", "US2-AS1")]
    public async Task Ready_returns_200_healthy_plain_text_when_the_database_is_reachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ReadinessPath, TestContext.Current.CancellationToken);

        await AssertPlainText(response, HttpStatusCode.OK, HealthyBody);
    }

    [Fact]
    [Trait("Requirement", "FR-003")]
    [Trait("Requirement", "US2-AS2")]
    [Trait("Requirement", "Edge-Case-UnreachableAtStartup")]
    public async Task Ready_returns_503_unhealthy_without_details_when_the_database_is_unreachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ReadinessPath, TestContext.Current.CancellationToken);

        var body = await AssertPlainText(response, HttpStatusCode.ServiceUnavailable, UnhealthyBody);
        foreach (var fragment in ForbiddenBodyFragments)
        {
            Assert.DoesNotContain(fragment, body, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("Requirement", "SC-003")]
    [Trait("Requirement", "US2-IndependentTest")]
    public async Task Ready_turns_from_200_to_503_when_the_database_stops()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var dedicatedDatabase = new PostgreSqlContainerFixture();
        await dedicatedDatabase.InitializeAsync();
        await using var factory = WalletApiFactory.WithConnectionString(dedicatedDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var whileRunning = await client.GetAsync(ReadinessPath, cancellationToken);
        await AssertPlainText(whileRunning, HttpStatusCode.OK, HealthyBody);

        await dedicatedDatabase.StopAsync();

        using var afterStop = await client.GetAsync(ReadinessPath, cancellationToken);
        await AssertPlainText(afterStop, HttpStatusCode.ServiceUnavailable, UnhealthyBody);
    }

    private static async Task<string> AssertPlainText(
        HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedBody)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(PlainTextMediaType, response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(expectedBody, body);
        return body;
    }
}
