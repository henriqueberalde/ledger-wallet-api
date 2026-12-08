using System.Text.Json;
using Wallet.Api.IntegrationTests.Support;

namespace Wallet.Api.IntegrationTests.OpenApi;

public class OpenApiDocumentTests(PostgreSqlContainerFixture database)
{
    private const string DocumentPath = "/openapi/v1.json";
    private const string AccountsPath = "/api/v1/accounts";
    private const string AccountByIdPath = "/api/v1/accounts/{id}";
    private const string LivePath = "/health/live";
    private const string ReadyPath = "/health/ready";

    private const string Json = "application/json";
    private const string ProblemJson = "application/problem+json";
    private const string PlainText = "text/plain";

    private static readonly string[] AccountFields = ["id", "ownerName", "ownerDocument", "balance", "createdAt"];

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Document_has_title_version_and_exactly_the_documented_paths()
    {
        using var document = await LoadAsync();

        Assert.Equal("Wallet API", document.Info.GetProperty("title").GetString());
        Assert.Equal("v1", document.Info.GetProperty("version").GetString());
        Assert.Equal(
            new[] { AccountsPath, AccountByIdPath, LivePath, ReadyPath }.Order(StringComparer.Ordinal),
            document.PathKeys().Order(StringComparer.Ordinal));
        Assert.Equal(["post"], document.OperationMethods(AccountsPath));
        Assert.Equal(["get"], document.OperationMethods(AccountByIdPath));
        Assert.Equal(["get"], document.OperationMethods(LivePath));
        Assert.Equal(["get"], document.OperationMethods(ReadyPath));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Create_account_has_operation_id_tag_and_a_required_json_request_body()
    {
        using var document = await LoadAsync();
        var operation = document.Operation(AccountsPath, "post");

        Assert.Equal("CreateAccount", operation.GetProperty("operationId").GetString());
        Assert.Equal(["Accounts"], document.Tags(operation));

        var body = document.RequestBody(operation);
        Assert.True(body.GetProperty("required").GetBoolean());
        Assert.Contains(Json, document.ContentTypes(body));

        var schema = document.ContentSchema(body, Json);
        var properties = document.Properties(schema);
        foreach (var field in new[] { "ownerName", "ownerDocument" })
        {
            Assert.True(properties.ContainsKey(field), $"Request schema lacks '{field}'.");
            Assert.Contains("string", document.Types(properties[field]));
            Assert.Contains(field, document.Required(schema));
        }
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Create_account_documents_exactly_201_400_409_415_and_500()
    {
        using var document = await LoadAsync();
        var operation = document.Operation(AccountsPath, "post");

        Assert.Equal(["201", "400", "409", "415", "500"], document.ResponseCodes(operation).Order(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Create_account_201_is_json_account_with_a_location_header()
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountsPath, "post"), "201");

        Assert.Equal([Json], document.ContentTypes(response));
        AssertAccountShape(document, document.ContentSchema(response, Json));

        Assert.True(response.TryGetProperty("headers", out var headers), "201 response has no headers.");
        Assert.True(headers.TryGetProperty("Location", out _), "201 response has no Location header.");
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Create_account_400_is_a_problem_json_validation_problem_with_errors_code_and_trace_id()
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountsPath, "post"), "400");

        Assert.Equal([ProblemJson], document.ContentTypes(response));
        var schema = document.ContentSchema(response, ProblemJson);
        AssertProblemShape(document, schema);

        var properties = document.Properties(schema);
        Assert.True(properties.ContainsKey("errors"), "Validation problem schema lacks 'errors'.");
        Assert.Contains("object", document.Types(properties["errors"]));
    }

    [Theory]
    [InlineData("409")]
    [InlineData("415")]
    [InlineData("500")]
    [Trait("Requirement", "FR-020")]
    public async Task Create_account_error_responses_are_problem_json_with_code_and_trace_id(string statusCode)
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountsPath, "post"), statusCode);

        Assert.Equal([ProblemJson], document.ContentTypes(response));
        AssertProblemShape(document, document.ContentSchema(response, ProblemJson));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Get_account_has_operation_id_tag_and_a_required_string_id_path_parameter()
    {
        using var document = await LoadAsync();
        var operation = document.Operation(AccountByIdPath, "get");

        Assert.Equal("GetAccount", operation.GetProperty("operationId").GetString());
        Assert.Equal(["Accounts"], document.Tags(operation));
        Assert.False(operation.TryGetProperty("requestBody", out _), "GET must not declare a request body.");

        var parameter = operation.GetProperty("parameters").EnumerateArray()
            .Select(document.Resolve)
            .Single(candidate => candidate.GetProperty("name").GetString() == "id");
        Assert.Equal("path", parameter.GetProperty("in").GetString());
        Assert.True(parameter.GetProperty("required").GetBoolean());
        Assert.Contains("string", document.Types(parameter.GetProperty("schema")));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Get_account_documents_exactly_200_404_and_500()
    {
        using var document = await LoadAsync();
        var operation = document.Operation(AccountByIdPath, "get");

        Assert.Equal(["200", "404", "500"], document.ResponseCodes(operation).Order(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Get_account_200_is_json_account()
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountByIdPath, "get"), "200");

        Assert.Equal([Json], document.ContentTypes(response));
        AssertAccountShape(document, document.ContentSchema(response, Json));
    }

    [Theory]
    [InlineData("404")]
    [InlineData("500")]
    [Trait("Requirement", "FR-020")]
    public async Task Get_account_error_responses_are_problem_json_with_code_and_trace_id(string statusCode)
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountByIdPath, "get"), statusCode);

        Assert.Equal([ProblemJson], document.ContentTypes(response));
        AssertProblemShape(document, document.ContentSchema(response, ProblemJson));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Account_schema_has_exactly_the_documented_fields_all_required()
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountByIdPath, "get"), "200");
        var schema = document.ContentSchema(response, Json);
        var properties = document.Properties(schema);

        Assert.Equal(AccountFields.Order(StringComparer.Ordinal), properties.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(AccountFields.Order(StringComparer.Ordinal), document.Required(schema).Order(StringComparer.Ordinal));

        AssertStringField(document, properties["id"], "uuid");
        AssertStringField(document, properties["ownerName"], format: null);
        AssertStringField(document, properties["ownerDocument"], format: null);
        AssertStringField(document, properties["createdAt"], "date-time");
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    [Trait("Requirement", "Principle-I-Money")]
    public async Task Account_balance_is_documented_as_a_decimal_number_and_not_a_string()
    {
        using var document = await LoadAsync();
        var response = document.Response(document.Operation(AccountByIdPath, "get"), "200");
        var balance = document.Properties(document.ContentSchema(response, Json))["balance"];

        Assert.Equal(["number"], document.Types(balance));
        Assert.Equal("decimal", document.Format(balance));
    }

    [Fact]
    [Trait("Requirement", "FR-020")]
    public async Task Health_probes_are_documented_as_plain_text_under_the_health_tag()
    {
        using var document = await LoadAsync();
        var live = document.Operation(LivePath, "get");
        var ready = document.Operation(ReadyPath, "get");

        Assert.Equal(["Health"], document.Tags(live));
        Assert.Equal(["Health"], document.Tags(ready));
        Assert.Equal(["200"], document.ResponseCodes(live));
        Assert.Equal(["200", "503"], document.ResponseCodes(ready).Order(StringComparer.Ordinal));

        Assert.Equal([PlainText], document.ContentTypes(document.Response(live, "200")));
        Assert.Equal([PlainText], document.ContentTypes(document.Response(ready, "200")));
        Assert.Equal([PlainText], document.ContentTypes(document.Response(ready, "503")));
    }

    private static void AssertAccountShape(OpenApiDocumentReader document, JsonElement schema)
    {
        var properties = document.Properties(schema);
        Assert.Equal(AccountFields.Order(StringComparer.Ordinal), properties.Keys.Order(StringComparer.Ordinal));
    }

    private static void AssertStringField(OpenApiDocumentReader document, JsonElement field, string? format)
    {
        Assert.Contains("string", document.Types(field));
        if (format is not null)
        {
            Assert.Equal(format, document.Format(field));
        }
    }

    private static void AssertProblemShape(OpenApiDocumentReader document, JsonElement schema)
    {
        var properties = document.Properties(schema);
        var required = document.Required(schema);

        foreach (var field in new[] { "code", "traceId" })
        {
            Assert.True(properties.ContainsKey(field), $"Problem schema lacks '{field}'.");
            Assert.Contains("string", document.Types(properties[field]));
            Assert.Contains(field, required);
        }

        foreach (var field in new[] { "type", "title", "status", "detail" })
        {
            Assert.True(properties.ContainsKey(field), $"Problem schema lacks '{field}'.");
        }
    }

    private async Task<OpenApiDocumentReader> LoadAsync()
    {
        await using var factory = WalletApiFactory.WithConnectionString(database.ConnectionString);
        using var client = factory.CreateClient();
        return await OpenApiDocumentReader.LoadAsync(client, DocumentPath, TestContext.Current.CancellationToken);
    }
}
