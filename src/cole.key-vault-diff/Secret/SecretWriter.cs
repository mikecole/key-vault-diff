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
        KeyVaultSecret source = await sourceClient.GetSecretAsync(name);

        try
        {
            await destinationClient.SetSecretAsync(CopyOf(source));
        }
        catch (RequestFailedException e) when (e.Status == 409)
        {
            // Key Vault answers 409 Conflict when a deleted-but-recoverable secret holds the name.
            return SecretWriteResult.SoftDeletedInDestination(name);
        }

        return SecretWriteResult.Copied(name);
    }

    private static KeyVaultSecret CopyOf(KeyVaultSecret source)
    {
        var copy = new KeyVaultSecret(source.Name, source.Value)
        {
            Properties =
            {
                ContentType = source.Properties.ContentType,
                NotBefore = source.Properties.NotBefore,
                ExpiresOn = source.Properties.ExpiresOn,
                Enabled = source.Properties.Enabled
            }
        };

        foreach (var tag in source.Properties.Tags)
        {
            copy.Properties.Tags[tag.Key] = tag.Value;
        }

        return copy;
    }
}
