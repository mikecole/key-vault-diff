using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Web;

namespace cole.key_vault_diff.Tests.Utility;

public static class LowkeyManagementApi
{
    public const string BaseUri = "https://localhost:8443/";

    private static readonly HttpClient _client = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            ClientCertificateOptions = ClientCertificateOption.Manual,
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };

        var client = new HttpClient(handler) { BaseAddress = new Uri(BaseUri) };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        return client;
    }

    public static async Task<bool> IsAvailable()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var response = await _client.GetAsync("ping", cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    public static async Task CreateVault(string vaultUri)
    {
        var response = await _client.PostAsync("management/vault",
            JsonContent.Create(new { BaseUri = vaultUri, RecoveryLevel = "Recoverable", RecoverableDays = 90 }));

        response.EnsureSuccessStatusCode();
    }

    public static Task DeleteVault(string vaultUri)
    {
        return SendDelete($"management/vault?baseUri={HttpUtility.UrlEncode(vaultUri)}");
    }

    public static Task PurgeDeletedVault(string vaultUri)
    {
        return SendDelete($"management/vault/purge?baseUri={HttpUtility.UrlEncode(vaultUri)}");
    }

    private static async Task SendDelete(string requestUri)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, requestUri);
        request.Content = JsonContent.Create("");

        var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
    }
}
