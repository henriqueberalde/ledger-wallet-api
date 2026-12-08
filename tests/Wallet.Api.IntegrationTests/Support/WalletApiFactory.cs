using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Wallet.Api.IntegrationTests.Support;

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

    /// <summary>Overrides ConnectionStrings:Wallet with the given value (null, empty or whitespace included).</summary>
    public static WalletApiFactory WithConnectionString(string? connectionString) =>
        new(overrideConnectionString: true, connectionString);

    /// <summary>Applies no override: configuration comes from appsettings and environment variables only.</summary>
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
                [new KeyValuePair<string, string?>(ConnectionStringKey, _connectionString)]));
    }
}
