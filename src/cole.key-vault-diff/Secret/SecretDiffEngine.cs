using Azure.Security.KeyVault.Secrets;

namespace cole.key_vault_diff.Secret;

public interface ISecretDiffEngine
{
    Task<List<SecretDiffResult>> GetDiff(SecretClient sourceClient, SecretClient destinationClient);
}

public class SecretDiffEngine : ISecretDiffEngine
{
    /// <summary>
    /// How many secrets are read at once by default. Key Vault throttles each vault per caller,
    /// so reading every secret at once fails with 429 responses on large vaults.
    /// </summary>
    public const int DefaultMaxConcurrentReads = 10;

    private readonly int _maxConcurrentReads;

    public SecretDiffEngine(int maxConcurrentReads = DefaultMaxConcurrentReads)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrentReads, 1);
        _maxConcurrentReads = maxConcurrentReads;
    }

    public async Task<List<SecretDiffResult>> GetDiff(SecretClient sourceClient, SecretClient destinationClient)
    {
        // Key Vault secret names are case-insensitive, so "Foo" and "foo" are the same secret.
        var sourceSecrets = await sourceClient.GetPropertiesOfSecretsAsync()
            .Where(c => !c.Managed)
            .ToDictionaryAsync(c => c.Name, StringComparer.OrdinalIgnoreCase);

        var destinationSecrets = await destinationClient.GetPropertiesOfSecretsAsync()
            .Where(c => !c.Managed)
            .ToDictionaryAsync(c => c.Name, StringComparer.OrdinalIgnoreCase);

        // A disabled secret's value can't be read, so it can be neither compared nor copied.
        var newAdds = sourceSecrets
            .Where(c => !destinationSecrets.ContainsKey(c.Key))
            .Select(c => new SecretDiffResult(c.Key, IsDisabled(c.Value) ? DiffOperation.Disabled : DiffOperation.Add));

        var newDeletes = destinationSecrets
            .Where(c => !sourceSecrets.ContainsKey(c.Key))
            .Select(c => new SecretDiffResult(c.Key, DiffOperation.Delete));

        using var readLimit = new SemaphoreSlim(_maxConcurrentReads);

        var matches = await Task.WhenAll(
            sourceSecrets
                .Where(c => destinationSecrets.ContainsKey(c.Key))
                .Select(async c =>
                {
                    var destinationProperties = destinationSecrets[c.Key];

                    if (IsDisabled(c.Value) || IsDisabled(destinationProperties))
                    {
                        return new SecretDiffResult(c.Key, DiffOperation.Disabled);
                    }

                    await readLimit.WaitAsync();
                    try
                    {
                        var sourceSecret = await sourceClient.GetSecretAsync(c.Key);
                        var destinationSecret = await destinationClient.GetSecretAsync(destinationProperties.Name);

                        return new SecretDiffResult(c.Key,
                            sourceSecret.Value.Value.Equals(destinationSecret.Value.Value)
                                ? DiffOperation.Equals
                                : DiffOperation.Modify);
                    }
                    finally
                    {
                        readLimit.Release();
                    }
                })
        );

        return newAdds.Concat(newDeletes).Concat(matches).OrderBy(c => c.KeyName).ToList();
    }

    private static bool IsDisabled(SecretProperties properties)
    {
        return properties.Enabled == false;
    }
}

public class SecretDiffResult
{
    public SecretDiffResult(string keyName, DiffOperation operation)
    {
        KeyName = keyName;
        Operation = operation;
    }

    public string KeyName { get; set; }
    public DiffOperation Operation { get; set; }
}

public enum DiffOperation
{
    Add,
    Delete,
    Equals,
    Modify,
    Disabled
}
