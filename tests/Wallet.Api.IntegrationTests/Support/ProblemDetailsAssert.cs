using System.Net;
using System.Text.Json;

namespace Wallet.Api.IntegrationTests.Support;

public static class ProblemDetailsAssert
{
    private static readonly Dictionary<string, string> Titles = new()
    {
        [AccountsContract.ValidationError] = "One or more validation errors occurred.",
        [AccountsContract.AccountNotFound] = "Account not found.",
        [AccountsContract.AccountAlreadyExists] = "Account already exists.",
        [AccountsContract.UnsupportedMediaType] = "Unsupported media type.",
        [AccountsContract.InternalError] = "An unexpected error occurred.",
    };

    /// <summary>Fixed detail per code (contracts/error-responses.md). Codes absent here must carry no detail.</summary>
    private static readonly Dictionary<string, string> Details = new()
    {
        [AccountsContract.AccountNotFound] = "No account exists with the given identifier.",
        [AccountsContract.AccountAlreadyExists] = "An account already exists for this owner document.",
        [AccountsContract.UnsupportedMediaType] = "The request body must be sent as application/json.",
    };

    private static readonly Dictionary<HttpStatusCode, string> Types = new()
    {
        [HttpStatusCode.BadRequest] = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        [HttpStatusCode.NotFound] = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        [HttpStatusCode.Conflict] = "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        [HttpStatusCode.UnsupportedMediaType] = "https://tools.ietf.org/html/rfc9110#section-15.5.16",
        [HttpStatusCode.InternalServerError] = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
    };

    /// <summary>
    /// Asserts status, problem+json media type, status member, code and a non-empty traceId.
    /// Also checks the documented title and type. When <paramref name="errorKeys"/> is given, the "errors"
    /// object must have exactly those keys; when it is null, the "errors" member must be absent.
    /// Returns the parsed body.
    /// </summary>
    public static async Task<JsonElement> AssertAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode,
        IReadOnlyCollection<string>? errorKeys = null)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(AccountsContract.ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);

        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(raw);
        var body = document.RootElement.Clone();

        Assert.Equal(JsonValueKind.Object, body.ValueKind);
        Assert.Equal((int)expectedStatus, body.GetProperty("status").GetInt32());
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
        Assert.Equal(Titles[expectedCode], body.GetProperty("title").GetString());
        Assert.Equal(Types[expectedStatus], body.GetProperty("type").GetString());

        if (Details.TryGetValue(expectedCode, out var expectedDetail))
        {
            Assert.Equal(expectedDetail, body.GetProperty("detail").GetString());
        }
        else
        {
            Assert.False(body.TryGetProperty("detail", out _));
        }

        if (errorKeys is not null)
        {
            var actual = body.GetProperty("errors").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal);
            Assert.Equal(errorKeys.Order(StringComparer.Ordinal), actual);
        }
        else
        {
            Assert.False(body.TryGetProperty("errors", out _));
        }

        return body;
    }
}
