using System.Net;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Configuration;

[Collection(EnvironmentVariableCollection.Name)]
public sealed class EnvironmentVariableConfigurationTests : IDisposable
{
    private const string EnvironmentVariableName = "ConnectionStrings__Wallet";
    private const string ReadinessPath = "/health/ready";

    private readonly string? _previousValue = Environment.GetEnvironmentVariable(EnvironmentVariableName);
    private readonly PostgreSqlContainerFixture _database;

    public EnvironmentVariableConfigurationTests(PostgreSqlContainerFixture database)
    {
        _database = database;
    }

    public void Dispose() => Environment.SetEnvironmentVariable(EnvironmentVariableName, _previousValue);

    [Fact]
    [Trait("Requirement", "FR-008")]
    public async Task Connection_string_from_the_environment_variable_makes_readiness_healthy()
    {
        Environment.SetEnvironmentVariable(EnvironmentVariableName, _database.ConnectionString);
        await using var factory = WalletApiFactory.WithoutOverride();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ReadinessPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
