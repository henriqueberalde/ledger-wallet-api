using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Wallet.Application.Accounts;
using Wallet.Infrastructure.Persistence;

namespace Wallet.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public const string DatabaseCheckName = "database";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>());
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                options.ConnectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName))
            .ValidateOnStart();

        services.AddDbContext<WalletDbContext>((provider, builder) =>
            builder.UseNpgsql(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        services.AddScoped<IAccountRepository, AccountRepository>();

        services.AddHealthChecks().AddDbContextCheck<WalletDbContext>(DatabaseCheckName);

        return services;
    }
}
