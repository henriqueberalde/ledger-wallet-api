using System.Text;
using System.Text.Json;

namespace Wallet.Api.IntegrationTests.Support;

/// <summary>POST /api/v1/accounts with a JSON body, shared by the account tests.</summary>
public static class AccountsApi
{
    public static Task<HttpResponseMessage> PostAsync(HttpClient client, string ownerName, string ownerDocument) =>
        PostAsync(client, new { ownerName, ownerDocument });

    public static async Task<HttpResponseMessage> PostAsync(HttpClient client, object payload)
    {
        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, AccountsContract.JsonMediaType);
        return await client.PostAsync(AccountsContract.AccountsPath, content, TestContext.Current.CancellationToken);
    }
}
