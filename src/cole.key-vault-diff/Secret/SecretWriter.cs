using Azure;
using Azure.Security.KeyVault.Secrets;

namespace cole.key_vault_diff.Secret;

public interface ISecretWriter
{
    /// <exception cref="SecretSoftDeletedException">
    /// The destination has a soft-deleted secret with this name.
    /// </exception>
    Task CreateSecret(SecretClient sourceClient, SecretClient destinationClient, string name);
}

public class SecretWriter : ISecretWriter
{
    public async Task CreateSecret(SecretClient sourceClient, SecretClient destinationClient, string name)
    {
        var value = await sourceClient.GetSecretAsync(name);

        try
        {
            await destinationClient.SetSecretAsync(new KeyVaultSecret(name, value.Value.Value));
        }
        catch (RequestFailedException e) when (e.Status == 409)
        {
            // Key Vault answers 409 Conflict when a deleted-but-recoverable secret holds the name.
            throw new SecretSoftDeletedException(name, e);
        }
    }
}
