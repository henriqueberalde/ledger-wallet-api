using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.Accounts;

public class CreateAccountValidationTests(PostgreSqlContainerFixture database)
{
    private const string UnsupportedMediaTypeDetail = "The request body must be sent as application/json.";

    private static readonly string[] OwnerNameOnly = [AccountsContract.OwnerNameField];
    private static readonly string[] OwnerDocumentOnly = [AccountsContract.OwnerDocumentField];
    private static readonly string[] BodyOnly = [AccountsContract.BodyField];
    private static readonly string[] BothFields = [AccountsContract.OwnerNameField, AccountsContract.OwnerDocumentField];

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [Trait("Requirement", "US1-AS3")]
    [Trait("Requirement", "FR-006")]
    public async Task Blank_or_missing_name_is_rejected_with_the_owner_name_key(string? name)
    {
        var cpf = TestCpf.Next();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostJsonAsync(client, Payload(name, cpf));

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerNameOnly);
        await AssertNoRowForCpfAsync(cpf);
    }

    [Fact]
    [Trait("Requirement", "US1-AS3")]
    [Trait("Requirement", "FR-006")]
    public async Task Name_of_201_characters_is_rejected_with_the_owner_name_key()
    {
        var name = TestOwnerName.NextTooLong();
        var cpf = TestCpf.Next();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostJsonAsync(client, Payload(name, cpf));

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerNameOnly);
        await AssertNoRowForCpfAsync(cpf);
        await AssertNoRowForTooLongNameAsync(name);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\u0000")]
    [Trait("Requirement", "Edge-Case-NameControlCharacters")]
    [Trait("Requirement", "FR-018")]
    public async Task Name_with_an_embedded_control_character_is_rejected_with_the_owner_name_key(string control)
    {
        var fresh = TestOwnerName.Next();
        var name = fresh.Insert(fresh.Length / 2, control);
        var cpf = TestCpf.Next();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostJsonAsync(client, Payload(name, cpf));

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerNameOnly);
        await AssertNoRowForCpfAsync(cpf);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("ten-digits")]
    [InlineData("twelve-digits")]
    [InlineData("with-letter")]
    [InlineData("wrong-check-digit")]
    [InlineData("repeated-digits")]
    [Trait("Requirement", "US1-AS4")]
    [Trait("Requirement", "FR-006")]
    public async Task Invalid_cpf_is_rejected_with_the_owner_document_key(string kind)
    {
        var name = TestOwnerName.Next();
        var fresh = TestCpf.Next();
        var cpf = kind switch
        {
            "missing" => null,
            "ten-digits" => fresh[..10],
            "twelve-digits" => fresh + "0",
            "with-letter" => "a" + fresh[1..],
            "wrong-check-digit" => TestCpf.NextWithWrongCheckDigit(),
            "repeated-digits" => "11111111111",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostJsonAsync(client, Payload(name, cpf));

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerDocumentOnly);
        await AssertNoRowForNameAsync(name);
    }

    [Theory]
    [InlineData("punctuation")]
    [InlineData("leading-space")]
    [Trait("Requirement", "Edge-Case-CpfFormatting")]
    [Trait("Requirement", "FR-006")]
    public async Task Formatted_cpf_is_rejected_with_the_owner_document_key(string kind)
    {
        var name = TestOwnerName.Next();
        var fresh = TestCpf.Next();
        var cpf = kind == "punctuation"
            ? $"{fresh[..3]}.{fresh[3..6]}.{fresh[6..9]}-{fresh[9..]}"
            : " " + fresh;
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostJsonAsync(client, Payload(name, cpf));

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerDocumentOnly);
        await AssertNoRowForNameAsync(name);
        await AssertNoRowForCpfAsync(fresh);
    }

    [Fact]
    [Trait("Requirement", "US1-AS5")]
    [Trait("Requirement", "FR-006")]
    public async Task Invalid_name_and_invalid_cpf_are_reported_together()
    {
        var name = TestOwnerName.NextTooLong();
        var cpf = TestCpf.NextWithWrongCheckDigit();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostJsonAsync(client, Payload(name, cpf));

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, BothFields);
        await AssertNoRowForCpfAsync(cpf);
        await AssertNoRowForTooLongNameAsync(name);
    }

    [Fact]
    [Trait("Requirement", "Edge-Case-CpfNotString")]
    [Trait("Requirement", "FR-006")]
    public async Task Cpf_sent_as_a_json_number_is_rejected_with_the_owner_document_key()
    {
        var name = TestOwnerName.Next();
        var digits = TestCpf.Next();
        var json = $$"""{"ownerName":"{{name}}","ownerDocument":{{digits}}}""";
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, json, AccountsContract.JsonMediaType);

        var problem = await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerDocumentOnly);
        AssertMessages(problem, AccountsContract.OwnerDocumentField, "The value has an invalid JSON type.");
        await AssertNoRowForNameAsync(name);
        await AssertNoRowForCpfAsync(digits);
    }

    [Fact]
    [Trait("Requirement", "FR-006")]
    [Trait("Requirement", "FR-012")]
    public async Task Name_sent_as_a_json_number_is_rejected_with_the_owner_name_key()
    {
        var cpf = TestCpf.Next();
        var json = $$"""{"ownerName":12345,"ownerDocument":"{{cpf}}"}""";
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, json, AccountsContract.JsonMediaType);

        var problem = await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, OwnerNameOnly);
        AssertMessages(problem, AccountsContract.OwnerNameField, "The value has an invalid JSON type.");
        await AssertNoRowForCpfAsync(cpf);
    }

    [Theory]
    [InlineData("truncated-object")]
    [InlineData("syntax-error-mid-document")]
    [InlineData("array")]
    [InlineData("string")]
    [Trait("Requirement", "US1-AS6")]
    [Trait("Requirement", "FR-012")]
    public async Task Body_that_is_not_a_json_object_is_rejected_with_the_body_key(string kind)
    {
        var name = TestOwnerName.Next();
        var cpf = TestCpf.Next();
        var json = kind switch
        {
            "truncated-object" => $$"""{"ownerName":"{{name}}","ownerDocument":""",
            "syntax-error-mid-document" => $$"""{"ownerName": tru, "ownerDocument": "{{cpf}}"}""",
            "array" => $$"""["{{cpf}}"]""",
            "string" => $"\"{cpf}\"",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, json, AccountsContract.JsonMediaType);

        var problem = await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, BodyOnly);
        AssertMessages(problem, AccountsContract.BodyField, "The request body must be a JSON object.");
        await AssertNoRowForNameAsync(name);
        await AssertNoRowForCpfAsync(cpf);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("")]
    [Trait("Requirement", "US1-AS6")]
    [Trait("Requirement", "FR-012")]
    public async Task Null_or_empty_json_body_is_rejected_with_the_body_key(string json)
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, json, AccountsContract.JsonMediaType);

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, BodyOnly);
    }

    [Fact]
    [Trait("Requirement", "FR-019")]
    [Trait("Requirement", "US1-AS6")]
    public async Task Empty_body_without_content_type_is_rejected_with_the_body_key()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, string.Empty, contentType: null);

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, BodyOnly);
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData(null)]
    [Trait("Requirement", "FR-019")]
    [Trait("Requirement", "Edge-Case-NonJsonContentType")]
    public async Task Body_not_sent_as_json_is_rejected_with_415(string? contentType)
    {
        var name = TestOwnerName.Next();
        var cpf = TestCpf.Next();
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, Payload(name, cpf).ToJsonString(), contentType);

        var problem = await ProblemDetailsAssert.AssertAsync(
            response, HttpStatusCode.UnsupportedMediaType, AccountsContract.UnsupportedMediaType);
        Assert.False(problem.TryGetProperty("errors", out _));
        Assert.Equal(UnsupportedMediaTypeDetail, problem.GetProperty("detail").GetString());
        await AssertNoRowForNameAsync(name);
        await AssertNoRowForCpfAsync(cpf);
    }

    [Fact]
    [Trait("Requirement", "FR-012")]
    [Trait("Requirement", "FR-019")]
    public async Task Production_host_rejects_invalid_json_with_400_validation_error()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithEnvironment("Production");
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(client, "{\"ownerName\":", AccountsContract.JsonMediaType);

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.BadRequest, AccountsContract.ValidationError, BodyOnly);
    }

    [Fact]
    [Trait("Requirement", "FR-012")]
    [Trait("Requirement", "FR-019")]
    public async Task Production_host_rejects_text_plain_with_415()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString).WithEnvironment("Production");
        using var client = factory.CreateClient();

        using var response = await PostRawAsync(
            client, Payload(TestOwnerName.Next(), TestCpf.Next()).ToJsonString(), "text/plain");

        await ProblemDetailsAssert.AssertAsync(response, HttpStatusCode.UnsupportedMediaType, AccountsContract.UnsupportedMediaType);
    }

    private static void AssertMessages(System.Text.Json.JsonElement problem, string key, params string[] expected) =>
        Assert.Equal(expected, problem.GetProperty("errors").GetProperty(key).EnumerateArray().Select(m => m.GetString()).ToArray());

    private static JsonObject Payload(string? ownerName, string? ownerDocument)
    {
        var payload = new JsonObject();
        if (ownerName is not null)
        {
            payload[AccountsContract.OwnerNameField] = ownerName;
        }

        if (ownerDocument is not null)
        {
            payload[AccountsContract.OwnerDocumentField] = ownerDocument;
        }

        return payload;
    }

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, JsonObject payload) =>
        PostRawAsync(client, payload.ToJsonString(), AccountsContract.JsonMediaType);

    private static async Task<HttpResponseMessage> PostRawAsync(HttpClient client, string body, string? contentType)
    {
        using var content = new StringContent(body, Encoding.UTF8);
        content.Headers.ContentType = contentType is null ? null : new(contentType) { CharSet = "utf-8" };
        return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
    }

    private async Task AssertNoRowForCpfAsync(string cpf) =>
        Assert.Equal(0, await AccountRows.CountByOwnerDocumentAsync(database.ConnectionString, cpf, TestContext.Current.CancellationToken));

    private async Task AssertNoRowForNameAsync(string name) =>
        Assert.Equal(0, await AccountRows.CountByOwnerNameAsync(database.ConnectionString, name, TestContext.Current.CancellationToken));

    private async Task AssertNoRowForTooLongNameAsync(string name)
    {
        var marker = name[..(name.IndexOf('-', StringComparison.Ordinal) + 1)];
        Assert.Equal(0, await AccountRows.CountByOwnerNamePrefixAsync(database.ConnectionString, marker, TestContext.Current.CancellationToken));
    }
}
