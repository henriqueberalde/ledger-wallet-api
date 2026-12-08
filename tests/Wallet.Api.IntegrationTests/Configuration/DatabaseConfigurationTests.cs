using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Wallet.Api.IntegrationTests.Support;
using Wallet.Infrastructure;

namespace Wallet.Api.IntegrationTests.Configuration;

public class DatabaseConfigurationTests
{
    // ObjectName reported by the ObjectDisposedException that a disposed DI container throws
    // (verified empirically: ServiceCollection().BuildServiceProvider(), Dispose(), GetService(...)).
    private const string DisposedContainerObjectName = "IServiceProvider";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-MissingOrEmptyConnectionString")]
    public async Task Infrastructure_validation_rejects_a_missing_empty_or_whitespace_connection_string(
        string? connectionString)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(
            [new KeyValuePair<string, string?>(HealthContract.ConnectionStringKey, connectionString)]);
        builder.Services.AddInfrastructure();
        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));

        Assert.Contains(HealthContract.ConnectionStringKey, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("Requirement", "FR-004")]
    [Trait("Requirement", "Edge-Case-MissingOrEmptyConnectionString")]
    public async Task Application_does_not_start_when_the_connection_string_is_missing_empty_or_whitespace(
        string? connectionString)
    {
        await using var factory = WalletApiFactory.WithConnectionString(connectionString);

        var exception = Record.Exception(() => factory.CreateClient());

        // With minimal hosting, WebApplicationFactory runs Program on another thread. When start-up validation
        // fails, Program exits and disposes the host's service provider while DeferredHost.StartAsync is still
        // resolving a service from it. Either OptionsValidationException or ObjectDisposedException can surface,
        // depending on timing. Both mean the app refused to start. An ObjectDisposedException is accepted only when
        // it comes from the disposed container; any other exception is a real failure.
        Assert.True(
            exception is OptionsValidationException
                || exception is ObjectDisposedException { ObjectName: DisposedContainerObjectName },
            $"Expected OptionsValidationException or ObjectDisposedException from {DisposedContainerObjectName} but got: " +
            $"{exception?.GetType().FullName ?? "no exception"}" +
            $"{(exception is ObjectDisposedException ode ? $" (ObjectName: {ode.ObjectName})" : string.Empty)}");
    }
}
