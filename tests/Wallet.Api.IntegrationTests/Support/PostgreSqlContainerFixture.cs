using Testcontainers.PostgreSql;
using Xunit;

namespace Wallet.Api.IntegrationTests.Support;

public sealed class PostgreSqlContainerFixture : IAsyncLifetime
{
    public const string Image = "postgres:17-alpine";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async Task StopAsync() => await _container.StopAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
