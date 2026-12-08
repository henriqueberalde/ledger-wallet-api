using Microsoft.Extensions.Options;

namespace Wallet.Infrastructure.Persistence;

public sealed class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
    private const string ConfigurationKey = "ConnectionStrings:" + DatabaseOptions.ConnectionStringName;

    public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
    {
        return string.IsNullOrWhiteSpace(options.ConnectionString)
            ? ValidateOptionsResult.Fail($"Configuration value '{ConfigurationKey}' must be set to a non-empty connection string.")
            : ValidateOptionsResult.Success;
    }
}
