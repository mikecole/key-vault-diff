namespace cole.key_vault_diff.Secret;

/// <summary>
/// Thrown when a secret can't be written because a soft-deleted secret with the same name
/// still exists in the destination vault.
/// </summary>
public class SecretSoftDeletedException : Exception
{
    public SecretSoftDeletedException(string secretName, Exception innerException)
        : base($"{secretName} is soft-deleted in the destination; recover or purge it first.", innerException)
    {
        SecretName = secretName;
    }

    public string SecretName { get; }
}
