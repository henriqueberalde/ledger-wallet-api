using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Wallet.Api.IntegrationTests.Support;

public sealed class WalletApiFactory : WebApplicationFactory<Program>
{
    private readonly bool _overrideConnectionString;
    private readonly string? _connectionString;
    private readonly Dictionary<string, string?> _extraSettings = [];
    private TimeProvider? _timeProvider;
    private Action<ILoggingBuilder>? _configureLogging;
    private string? _environment;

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

    /// <summary>Replaces the host's TimeProvider. Call before the first client is created.</summary>
    public WalletApiFactory WithTimeProvider(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        return this;
    }

    /// <summary>Adds a logger provider that receives every level. Call before the first client is created.</summary>
    public WalletApiFactory WithLoggerProvider<TProvider>(TProvider provider)
        where TProvider : class, ILoggerProvider
    {
        _configureLogging += logging =>
        {
            logging.AddProvider(provider);
            logging.AddFilter<TProvider>(category: null, LogLevel.Trace);
        };
        return this;
    }

    /// <summary>Sets the host environment (for example "Production"). Call before the first client is created.</summary>
    public WalletApiFactory WithEnvironment(string environment)
    {
        _environment = environment;
        return this;
    }

    /// <summary>Overrides one extra configuration key. Call before the first client is created.</summary>
    public WalletApiFactory WithSetting(string key, string? value)
    {
        _extraSettings[key] = value;
        return this;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (_environment is not null)
        {
            builder.UseEnvironment(_environment);
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            if (_overrideConnectionString)
            {
                configuration.AddInMemoryCollection(
                    [new KeyValuePair<string, string?>(HealthContract.ConnectionStringKey, _connectionString)]);
            }

            if (_extraSettings.Count > 0)
            {
                configuration.AddInMemoryCollection(_extraSettings);
            }
        });

        if (_timeProvider is not null)
        {
            var timeProvider = _timeProvider;
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(timeProvider);
            });
        }

        if (_configureLogging is not null)
        {
            builder.ConfigureLogging(_configureLogging);
        }
    }
}
