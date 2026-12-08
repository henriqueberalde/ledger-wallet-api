using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Wallet.Api.IntegrationTests.Architecture;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.OpenApi;

public class ApiDocumentationAvailabilityTests(PostgreSqlContainerFixture database)
{
    private const string DocumentPath = "/openapi/v1.json";
    private const string ScalarPath = "/scalar";
    private const string EnabledKey = "ApiDocumentation:Enabled";
    private const string DevelopmentEnvironment = "Development";

    // ObjectName reported by the ObjectDisposedException that a disposed DI container throws
    // (see DatabaseConfigurationTests).
    private const string DisposedContainerObjectName = "IServiceProvider";

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Openapi_document_is_served_as_json_in_development()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString)
            .WithEnvironment(DevelopmentEnvironment);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(DocumentPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Scalar_ui_is_served_as_html_in_development_and_references_the_document()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString)
            .WithEnvironment(DevelopmentEnvironment);
        using var client = factory.CreateClient();

        // Follows redirects (the default): the final response must be the HTML page.
        using var response = await client.GetAsync(ScalarPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        // Scalar writes the document URL relative to the app root, so the leading slash is not part of the check.
        Assert.Contains(DocumentPath.TrimStart('/'), body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DocumentPath)]
    [InlineData(ScalarPath)]
    [Trait("Requirement", "FR-020")]
    public async Task Documentation_routes_return_404_when_disabled(string path)
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString)
            .WithSetting(EnabledKey, "false");
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Application_does_not_start_when_the_documentation_switch_is_not_a_boolean()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString)
            .WithSetting(EnabledKey, "maybe");

        var exception = Record.Exception(() => factory.CreateClient());

        // Same start-up race as DatabaseConfigurationTests: the failure may surface as the original
        // exception or as the disposed container, and both mean the app refused to start. A configuration
        // exception only counts when it names the offending key, so unrelated start-up failures fail the test.
        var refusedToStart = exception switch
        {
            ObjectDisposedException { ObjectName: DisposedContainerObjectName } => true,
            OptionsValidationException => MentionsKey(exception),
            not null when exception.GetType() == typeof(InvalidOperationException) => MentionsKey(exception),
            _ => false,
        };

        Assert.True(
            refusedToStart,
            $"Expected a start-up failure naming {EnabledKey} but got: {exception?.GetType().FullName ?? "no exception"}: {exception?.Message}");
    }

    private static bool MentionsKey(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current.Message.Contains(EnabledKey, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    [Theory]
    [InlineData("appsettings.json", false)]
    [InlineData("appsettings.Development.json", true)]
    [Trait("Requirement", "FR-020")]
    public void Committed_defaults_set_the_documentation_switch(string fileName, bool expected)
    {
        var path = Path.Combine(RepositoryRoot.Path, "src", "Wallet.Api", fileName);

        Assert.True(File.Exists(path), $"{fileName} does not exist.");
        using var document = JsonDocument.Parse(
            File.ReadAllText(path),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        var found = document.RootElement.TryGetProperty("ApiDocumentation", out var section);
        var enabled = default(JsonElement);
        found = found && section.TryGetProperty("Enabled", out enabled);
        Assert.True(found, $"{fileName} has no ApiDocumentation:Enabled.");
        Assert.Equal(expected ? JsonValueKind.True : JsonValueKind.False, enabled.ValueKind);
    }
}
