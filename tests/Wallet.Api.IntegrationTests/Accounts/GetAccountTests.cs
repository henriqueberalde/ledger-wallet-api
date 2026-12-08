using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Accounts;

public class GetAccountTests(PostgreSqlContainerFixture database)
{
    [Fact]
    [Trait("Requirement", "US3-AS1")]
    [Trait("Requirement", "FR-010")]
    [Trait("Requirement", "FR-021")]
    [Trait("Requirement", "SC-001")]
    public async Task Get_by_id_and_by_location_return_exactly_the_create_response()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var created = await PostAsync(client, TestOwnerName.Next(), TestCpf.Next());

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdRaw = await created.Content.ReadAsStringAsync(cancellationToken);
        using var createdJson = JsonDocument.Parse(createdRaw);
        var id = createdJson.RootElement.GetProperty("id").GetString()!;
        var location = created.Headers.Location;
        Assert.NotNull(location);

        using var byId = await client.GetAsync($"{AccountsContract.AccountsPath}/{id}", cancellationToken);
        using var byLocation = await client.GetAsync(location, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, byId.StatusCode);
        Assert.Equal(AccountsContract.JsonMediaType, byId.Content.Headers.ContentType?.MediaType);
        Assert.Equal(createdRaw, await byId.Content.ReadAsStringAsync(cancellationToken));
        Assert.Equal(HttpStatusCode.OK, byLocation.StatusCode);
        Assert.Equal(createdRaw, await byLocation.Content.ReadAsStringAsync(cancellationToken));
        Assert.Contains("\"balance\":0.0000", createdRaw, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Requirement", "US3-AS2")]
    [Trait("Requirement", "FR-011")]
    public async Task Get_of_an_unknown_id_returns_404_account_not_found()
    {
        var logs = new CapturingLoggerProvider();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithLoggerProvider(logs);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AccountsContract.AccountsPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.NotFound, AccountsContract.AccountNotFound);
        Assert.DoesNotContain(logs.Entries, e =>
            e.Level >= LogLevel.Error
            && (e.Category == "Wallet.Api.Errors.ProblemDetailsExceptionHandler"
                || e.Category == "Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware"));
    }

    [Fact]
    [Trait("Requirement", "US3-AS3")]
    [Trait("Requirement", "FR-011")]
    public async Task Get_of_a_non_guid_id_returns_404_account_not_found()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{AccountsContract.AccountsPath}/abc", TestContext.Current.CancellationToken);

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.NotFound, AccountsContract.AccountNotFound);
    }

    [Fact]
    [Trait("Requirement", "FR-010")]
    [Trait("Requirement", "FR-013")]
    [Trait("Requirement", "FR-016")]
    [Trait("Requirement", "Research-R7")]
    public async Task Get_of_a_stored_row_that_breaks_a_domain_rule_returns_500_and_never_exposes_the_cpf()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var id = Guid.CreateVersion7();
        var corruptCpf = TestCpf.NextWithWrongCheckDigit();
        await AccountRows.InsertAsync(database.ConnectionString, id, TestOwnerName.Next(), corruptCpf, cancellationToken);
        var logs = new CapturingLoggerProvider();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithLoggerProvider(logs);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{AccountsContract.AccountsPath}/{id}", cancellationToken);

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(AccountsContract.ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(raw);
        Assert.Equal(AccountsContract.InternalError, problem.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain(corruptCpf, raw, StringComparison.Ordinal);
        Assert.DoesNotContain(logs.Entries, e => e.ContainsText(corruptCpf));
        Assert.Contains(logs.Entries, e =>
            e.Level >= LogLevel.Error
            && (e.ExceptionText?.Contains("System.InvalidOperationException: A stored account row violates a domain rule.", StringComparison.Ordinal) ?? false));
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string ownerName, string ownerDocument)
    {
        var payload = JsonSerializer.Serialize(new { ownerName, ownerDocument });
        using var content = new StringContent(payload, Encoding.UTF8, AccountsContract.JsonMediaType);
        return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
    }
}
