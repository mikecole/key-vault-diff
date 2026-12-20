using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

namespace cole.key_vault_diff.Secret;

public interface ISecretClientFactory
{
    SecretClient Create(string vaultName);
}

public class SecretClientFactory : ISecretClientFactory
{
    private readonly ICredentialProvider _credentials;

    public SecretClientFactory(ICredentialProvider credentials)
    {
        _credentials = credentials;
    }

    public SecretClient Create(string vaultName)
    {
        var uri = GetVaultUri(vaultName);
        return new SecretClient(uri, _credentials.GetCredential(GetAuthorityHost(uri)));
    }

    /// <summary>
    /// Accepts a vault name (public Azure), a full vault URI, or a vault host name. Vault names can't
    /// contain dots, so a value with one is a host name, as used by other clouds and private endpoints.
    /// </summary>
    public static Uri GetVaultUri(string vault)
    {
        if (vault.Contains("://"))
        {
            return new Uri(vault);
        }

        return vault.Contains('.')
            ? new Uri($"https://{vault}/")
            : new Uri($"https://{vault}.vault.azure.net/");
    }

    /// <summary>
    /// The sign-in authority for the vault's cloud, worked out from its domain. Returns
    /// <see langword="null"/> for public Azure and unknown domains, so the credential keeps its default
    /// (which honors <c>AZURE_AUTHORITY_HOST</c>).
    /// </summary>
    public static Uri? GetAuthorityHost(Uri vaultUri)
    {
        var host = vaultUri.Host;

        if (host.EndsWith(".vault.usgovcloudapi.net", StringComparison.OrdinalIgnoreCase))
        {
            return AzureAuthorityHosts.AzureGovernment;
        }

        if (host.EndsWith(".vault.azure.cn", StringComparison.OrdinalIgnoreCase))
        {
            return AzureAuthorityHosts.AzureChina;
        }

        return null;
    }
}
