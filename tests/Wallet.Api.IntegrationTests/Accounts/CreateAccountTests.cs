using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Accounts;

public class CreateAccountTests(PostgreSqlContainerFixture database)
{
    private const string LiteralCpf = "52998224725";
    private static readonly DateTimeOffset FixedInstant = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Requirement", "US1-AS1")]
    [Trait("Requirement", "FR-001")]
    [Trait("Requirement", "FR-009")]
    [Trait("Requirement", "FR-014")]
    [Trait("Requirement", "FR-015")]
    [Trait("Requirement", "FR-021")]
    public async Task Create_returns_201_with_location_and_the_documented_body()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = CreateFactory(new FakeTimeProvider(FixedInstant));
        using var client = factory.CreateClient();

        using var response = await PostAsync(client, new { ownerName = "Maria Silva", ownerDocument = LiteralCpf });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadBodyAsync(response);
        var id = Guid.Parse(body.GetProperty("id").GetString()!);
        Assert.Equal(7, id.Version);
        Assert.Equal($"/api/v1/accounts/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal("Maria Silva", body.GetProperty("ownerName").GetString());
        Assert.Equal(LiteralCpf, body.GetProperty("ownerDocument").GetString());
        Assert.Equal(JsonValueKind.Number, body.GetProperty("balance").ValueKind);
        Assert.Equal("0.0000", body.GetProperty("balance").GetRawText());
        Assert.Equal("2026-12-07T15:00:00.000Z", body.GetProperty("createdAt").GetString());
        Assert.False(body.TryGetProperty("status", out _));
        Assert.False(body.TryGetProperty("updatedAt", out _));

        Assert.Equal(1, await AccountRows.CountByOwnerDocumentAsync(database.ConnectionString, LiteralCpf, cancellationToken));
        Assert.Equal(["0.0000"], await AccountRows.BalancesByOwnerDocumentAsync(database.ConnectionString, LiteralCpf, cancellationToken));
    }

    [Fact]
    [Trait("Requirement", "US1-AS2")]
    [Trait("Requirement", "FR-002")]
    public async Task Create_assigns_distinct_ids_that_sort_in_creation_order()
    {
        var clock = new FakeTimeProvider(FixedInstant);
        await using var factory = CreateFactory(clock);
        using var client = factory.CreateClient();

        using var first = await PostAsync(client, new { ownerName = TestOwnerName.Next(), ownerDocument = TestCpf.Next() });
        clock.Advance(TimeSpan.FromMilliseconds(1));
        using var second = await PostAsync(client, new { ownerName = TestOwnerName.Next(), ownerDocument = TestCpf.Next() });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var firstId = (await ReadBodyAsync(first)).GetProperty("id").GetString()!;
        var secondId = (await ReadBodyAsync(second)).GetProperty("id").GetString()!;
        Assert.NotEqual(firstId, secondId);
        Assert.True(string.CompareOrdinal(secondId, firstId) > 0, $"{secondId} should sort after {firstId}");
    }

    [Fact]
    [Trait("Requirement", "Edge-Case-UnknownFields")]
    [Trait("Requirement", "FR-009")]
    public async Task Create_ignores_unknown_fields_supplied_by_the_client()
    {
        var clock = new FakeTimeProvider(FixedInstant);
        await using var factory = CreateFactory(clock);
        using var client = factory.CreateClient();
        var suppliedId = Guid.NewGuid().ToString();

        using var response = await PostAsync(client, new
        {
            ownerName = TestOwnerName.Next(),
            ownerDocument = TestCpf.Next(),
            balance = 100,
            id = suppliedId,
            createdAt = "2000-01-01T00:00:00Z",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadBodyAsync(response);
        Assert.Equal("0.0000", body.GetProperty("balance").GetRawText());
        Assert.NotEqual(suppliedId, body.GetProperty("id").GetString());
        Assert.Equal("2026-12-07T15:00:00.000Z", body.GetProperty("createdAt").GetString());
    }

    [Fact]
    [Trait("Requirement", "Edge-Case-NameNonAscii")]
    [Trait("Requirement", "FR-004")]
    public async Task Create_trims_the_name_and_keeps_non_ascii_characters()
    {
        await using var factory = CreateFactory(new FakeTimeProvider(FixedInstant));
        using var client = factory.CreateClient();

        using var response = await PostAsync(client, new { ownerName = "  João Conceição  ", ownerDocument = TestCpf.Next() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("João Conceição", (await ReadBodyAsync(response)).GetProperty("ownerName").GetString());
    }

    [Fact]
    [Trait("Requirement", "FR-004")]
    public async Task Create_accepts_a_name_of_exactly_200_characters()
    {
        await using var factory = CreateFactory(new FakeTimeProvider(FixedInstant));
        using var client = factory.CreateClient();
        var name = TestOwnerName.Next().PadRight(200, 'x');
        Assert.Equal(200, name.Length);

        using var response = await PostAsync(client, new { ownerName = name, ownerDocument = TestCpf.Next() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(name, (await ReadBodyAsync(response)).GetProperty("ownerName").GetString());
    }

    [Fact]
    [Trait("Requirement", "FR-021")]
    public async Task Create_truncates_created_at_to_milliseconds()
    {
        var instant = new DateTimeOffset(2026, 12, 7, 15, 0, 0, TimeSpan.Zero).AddTicks(1_234_567);
        await using var factory = CreateFactory(new FakeTimeProvider(instant));
        using var client = factory.CreateClient();

        using var response = await PostAsync(client, new { ownerName = TestOwnerName.Next(), ownerDocument = TestCpf.Next() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("2026-12-07T15:00:00.123Z", (await ReadBodyAsync(response)).GetProperty("createdAt").GetString());
    }

    private WalletApiFactory CreateFactory(TimeProvider timeProvider) =>
        WalletApiFactory.WithConnectionString(database.ConnectionString).WithTimeProvider(timeProvider);

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, object payload)
    {
        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, AccountsContract.JsonMediaType);
        return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(raw);
        return document.RootElement.Clone();
    }
}
