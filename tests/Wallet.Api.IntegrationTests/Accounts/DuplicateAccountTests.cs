using System.Net;
using System.Text;
using System.Text.Json;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Accounts;

public class DuplicateAccountTests(PostgreSqlContainerFixture database)
{
    [Fact]
    [Trait("Requirement", "US2-AS1")]
    [Trait("Requirement", "FR-007")]
    [Trait("Requirement", "SC-004")]
    public async Task Second_create_with_the_same_cpf_returns_409_and_keeps_the_first_account_untouched()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var cpf = TestCpf.Next();
        var nameA = TestOwnerName.Next();
        var nameB = TestOwnerName.Next();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var first = await PostAsync(client, nameA, cpf);
        using var second = await PostAsync(client, nameB, cpf);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await ProblemDetailsAssert.AssertAsync(second, HttpStatusCode.Conflict, AccountsContract.AccountAlreadyExists);
        Assert.Equal(1, await AccountRows.CountByOwnerDocumentAsync(database.ConnectionString, cpf, cancellationToken));
        Assert.Equal(1, await AccountRows.CountByOwnerNameAsync(database.ConnectionString, nameA, cancellationToken));
        Assert.Equal(0, await AccountRows.CountByOwnerNameAsync(database.ConnectionString, nameB, cancellationToken));
        Assert.Equal(["0.0000"], await AccountRows.BalancesByOwnerDocumentAsync(database.ConnectionString, cpf, cancellationToken));
    }

    [Fact]
    [Trait("Requirement", "US2-AS3")]
    [Trait("Requirement", "FR-017")]
    public async Task Conflict_body_does_not_reveal_the_existing_accounts_id_or_owner_name()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var cpf = TestCpf.Next();
        var nameA = TestOwnerName.Next();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var first = await PostAsync(client, nameA, cpf);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var created = JsonDocument.Parse(await first.Content.ReadAsStringAsync(cancellationToken));
        var id = created.RootElement.GetProperty("id").GetString()!;

        var nameB = TestOwnerName.Next();
        using var second = await PostAsync(client, nameB, cpf);

        await ProblemDetailsAssert.AssertAsync(second, HttpStatusCode.Conflict, AccountsContract.AccountAlreadyExists);
        var raw = await second.Content.ReadAsStringAsync(cancellationToken);
        Assert.DoesNotContain(id, raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(nameA, raw, StringComparison.Ordinal);
        Assert.DoesNotContain(cpf, raw, StringComparison.Ordinal);
        Assert.DoesNotContain(nameB, raw, StringComparison.Ordinal);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string ownerName, string ownerDocument)
    {
        var payload = JsonSerializer.Serialize(new { ownerName, ownerDocument });
        using var content = new StringContent(payload, Encoding.UTF8, AccountsContract.JsonMediaType);
        return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
    }
}
