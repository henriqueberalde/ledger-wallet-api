namespace Wallet.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string ConnectionStringName = "Wallet";

    public string? ConnectionString { get; set; }
}
