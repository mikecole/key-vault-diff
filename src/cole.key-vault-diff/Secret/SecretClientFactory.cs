using Azure.Core;
using Azure.Security.KeyVault.Secrets;

namespace cole.key_vault_diff.Secret;

public interface ISecretClientFactory
{
    SecretClient Create(string vaultName);
}

public class SecretClientFactory : ISecretClientFactory
{
    private readonly TokenCredential _credential;

    public SecretClientFactory(TokenCredential credential)
    {
        _credential = credential;
    }

    public SecretClient Create(string vaultName)
    {
        return new SecretClient(GetVaultUri(vaultName), _credential);
    }

    public static Uri GetVaultUri(string vaultName)
    {
        return new Uri($"https://{vaultName}.vault.azure.net/");
    }
}
