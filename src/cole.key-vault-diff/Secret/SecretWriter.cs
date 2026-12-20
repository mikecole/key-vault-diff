using Azure;
using Azure.Security.KeyVault.Secrets;

namespace cole.key_vault_diff.Secret;

public interface ISecretWriter
{
    Task<SecretWriteResult> CreateSecret(SecretClient sourceClient, SecretClient destinationClient, string name);
}

public class SecretWriter : ISecretWriter
{
    public async Task<SecretWriteResult> CreateSecret(SecretClient sourceClient, SecretClient destinationClient,
        string name)
    {
        var value = await sourceClient.GetSecretAsync(name);

        try
        {
            await destinationClient.SetSecretAsync(new KeyVaultSecret(name, value.Value.Value));
        }
        catch (RequestFailedException e) when (e.Status == 409)
        {
            // Key Vault answers 409 Conflict when a deleted-but-recoverable secret holds the name.
            return SecretWriteResult.SoftDeletedInDestination(name);
        }

        return SecretWriteResult.Copied(name);
    }
}
