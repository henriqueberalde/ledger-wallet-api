using System.Net;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Health;

public class ReadinessTests(PostgreSqlContainerFixture database)
{
    private static readonly string[] ForbiddenBodyFragments = ["db.invalid", "Host=", "Npgsql", "Exception"];

    [Fact]
    [Trait("Requirement", "FR-002")]
    [Trait("Requirement", "FR-007")]
    [Trait("Requirement", "US2-AS1")]
    public async Task Ready_returns_200_healthy_plain_text_when_the_database_is_reachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(HealthContract.ReadinessPath, TestContext.Current.CancellationToken);

        await HealthResponseAssert.PlainTextAsync(response, HttpStatusCode.OK, HealthContract.HealthyBody);
    }

    [Fact]
    [Trait("Requirement", "FR-003")]
    [Trait("Requirement", "US2-AS2")]
    [Trait("Requirement", "Edge-Case-UnreachableAtStartup")]
    public async Task Ready_returns_503_unhealthy_without_details_when_the_database_is_unreachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(HealthContract.ReadinessPath, TestContext.Current.CancellationToken);

        var body = await HealthResponseAssert.PlainTextAsync(response, HttpStatusCode.ServiceUnavailable, HealthContract.UnhealthyBody);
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

        using var whileRunning = await client.GetAsync(HealthContract.ReadinessPath, cancellationToken);
        await HealthResponseAssert.PlainTextAsync(whileRunning, HttpStatusCode.OK, HealthContract.HealthyBody);

        await dedicatedDatabase.StopAsync();

        using var afterStop = await client.GetAsync(HealthContract.ReadinessPath, cancellationToken);
        await HealthResponseAssert.PlainTextAsync(afterStop, HttpStatusCode.ServiceUnavailable, HealthContract.UnhealthyBody);
    }
}
