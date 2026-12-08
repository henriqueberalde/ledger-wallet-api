using System.Net;
using System.Text;
using System.Text.Json;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Errors;

public class InternalErrorTests
{
    private static readonly string[] ForbiddenBodyFragments =
        ["db.invalid", "Host=", "Npgsql", "Exception", "SELECT", "INSERT", "at Wallet."];

    [Fact]
    [Trait("Requirement", "FR-013")]
    [Trait("Requirement", "Edge-Case-DatabaseUnavailable")]
    public async Task Create_returns_500_internal_error_without_internals_when_the_database_is_unreachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();
        var payload = JsonSerializer.Serialize(new { ownerName = TestOwnerName.Next(), ownerDocument = TestCpf.Next() });
        using var content = new StringContent(payload, Encoding.UTF8, AccountsContract.JsonMediaType);

        using var response = await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);

        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(AccountsContract.ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(raw);
        var problem = document.RootElement;
        Assert.Equal(AccountsContract.InternalError, problem.GetProperty("code").GetString());
        Assert.Equal("An unexpected error occurred.", problem.GetProperty("title").GetString());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.6.1", problem.GetProperty("type").GetString());
        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.False(problem.TryGetProperty("detail", out _));
        Assert.False(problem.TryGetProperty("errors", out _));
        foreach (var fragment in ForbiddenBodyFragments)
        {
            Assert.DoesNotContain(fragment, raw, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("Requirement", "FR-013")]
    [Trait("Requirement", "FR-010")]
    public async Task Get_returns_500_internal_error_without_internals_when_the_database_is_unreachable()
    {
        await using var factory = WalletApiFactory.WithConnectionString(UnreachableDatabase.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"{AccountsContract.AccountsPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(AccountsContract.ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(raw);
        var problem = document.RootElement;
        Assert.Equal(AccountsContract.InternalError, problem.GetProperty("code").GetString());
        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.False(problem.TryGetProperty("detail", out _));
        foreach (var fragment in ForbiddenBodyFragments)
        {
            Assert.DoesNotContain(fragment, raw, StringComparison.Ordinal);
        }
    }
}
