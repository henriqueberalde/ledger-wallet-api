using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// Hosts the real API. The connection string is either overridden with a value (including null,
/// empty or whitespace) or left untouched so that configuration sources such as environment
/// variables decide.
/// </summary>
public sealed class WalletApiFactory : WebApplicationFactory<Program>
{
    private const string ConnectionStringKey = "ConnectionStrings:Wallet";

    private readonly bool _overrideConnectionString;
    private readonly string? _connectionString;

    private WalletApiFactory(bool overrideConnectionString, string? connectionString)
    {
        _overrideConnectionString = overrideConnectionString;
        _connectionString = connectionString;
    }

    /// <summary>Overrides <c>ConnectionStrings:Wallet</c>; null, empty and whitespace are valid overrides.</summary>
    public static WalletApiFactory WithConnectionString(string? connectionString) =>
        new(overrideConnectionString: true, connectionString);

    /// <summary>Applies no override, leaving the value to appsettings and environment variables.</summary>
    public static WalletApiFactory WithoutOverride() =>
        new(overrideConnectionString: false, connectionString: null);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (!_overrideConnectionString)
        {
            return;
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(
            [
                new KeyValuePair<string, string?>(ConnectionStringKey, _connectionString),
            ]));
    }
}
