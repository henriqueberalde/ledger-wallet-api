using Microsoft.Extensions.Options;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Configuration;

public class DatabaseConfigurationTests
{
    private const string ConnectionStringKey = "ConnectionStrings:Wallet";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-MissingOrEmptyConnectionString")]
    public async Task Host_does_not_start_when_the_connection_string_is_missing_empty_or_whitespace(
        string? connectionString)
    {
        await using var factory = WalletApiFactory.WithConnectionString(connectionString);

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains(ConnectionStringKey, exception.Message, StringComparison.Ordinal);
    }
}
