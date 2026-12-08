using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Accounts;

public class AccountLoggingTests(PostgreSqlContainerFixture database)
{
    [Fact]
    [Trait("Requirement", "FR-016")]
    public async Task Successful_create_logs_the_account_id_and_never_the_cpf()
    {
        var cpf = TestCpf.Next();
        var logs = new CapturingLoggerProvider();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithLoggerProvider(logs);
        using var client = factory.CreateClient();

        using var response = await PostAsync(client, TestOwnerName.Next(), cpf);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var id = body.RootElement.GetProperty("id").GetString()!;
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Information && e.Message.Contains(id, StringComparison.Ordinal));
        Assert.Contains(logs.Entries, e => e.Category.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(logs.Entries, e => e.ContainsText(cpf));
    }

    [Fact]
    [Trait("Requirement", "FR-016")]
    public async Task Rejected_create_never_logs_the_cpf()
    {
        var cpf = TestCpf.Next();
        var logs = new CapturingLoggerProvider();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithLoggerProvider(logs);
        using var client = factory.CreateClient();

        using var response = await PostAsync(client, TestOwnerName.NextTooLong(), cpf);

        await ProblemDetailsAssert.AssertAsync(
            response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, [AccountsContract.OwnerNameField]);
        Assert.DoesNotContain(logs.Entries, e => e.ContainsText(cpf));
    }

    [Fact]
    [Trait("Requirement", "FR-016")]
    public async Task Conflicting_create_never_logs_the_cpf()
    {
        var cpf = TestCpf.Next();
        var logs = new CapturingLoggerProvider();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithLoggerProvider(logs);
        using var client = factory.CreateClient();

        using var first = await PostAsync(client, TestOwnerName.Next(), cpf);
        using var second = await PostAsync(client, TestOwnerName.Next(), cpf);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await ProblemDetailsAssert.AssertAsync(second, HttpStatusCode.Conflict, AccountsContract.AccountAlreadyExists);
        Assert.DoesNotContain(logs.Entries, e => e.ContainsText(cpf));
        Assert.Contains(logs.Entries, e =>
            e.Level == LogLevel.Error
            && e.Category.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            && (e.ExceptionText?.Contains("ux_accounts_owner_document", StringComparison.Ordinal) ?? false));
        Assert.DoesNotContain(logs.Entries, e =>
            e.Level >= LogLevel.Error
            && (e.Category == "Wallet.Api.Errors.ProblemDetailsExceptionHandler"
                || e.Category == "Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware"));
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string ownerName, string ownerDocument)
    {
        var payload = JsonSerializer.Serialize(new { ownerName, ownerDocument });
        using var content = new StringContent(payload, Encoding.UTF8, AccountsContract.JsonMediaType);
        return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
    }
}
