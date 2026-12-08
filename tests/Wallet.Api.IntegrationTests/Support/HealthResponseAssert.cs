using System.Net;

namespace Wallet.Api.IntegrationTests.Support;

public static class HealthResponseAssert
{
    /// <summary>Asserts the status code, the text/plain media type and the exact body; returns the body.</summary>
    public static async Task<string> PlainTextAsync(
        HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedBody)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(HealthContract.PlainTextMediaType, response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(expectedBody, body);
        return body;
    }
}
