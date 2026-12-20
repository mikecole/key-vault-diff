namespace cole.key_vault_diff.Secret;

public enum SecretWriteStatus
{
    Copied,

    /// <summary>The destination has a soft-deleted secret with this name, so it can't be written.</summary>
    SoftDeletedInDestination
}

public sealed record SecretWriteResult(string SecretName, SecretWriteStatus Status)
{
    public bool Succeeded => Status == SecretWriteStatus.Copied;

    public static SecretWriteResult Copied(string secretName) => new(secretName, SecretWriteStatus.Copied);

    public static SecretWriteResult SoftDeletedInDestination(string secretName) =>
        new(secretName, SecretWriteStatus.SoftDeletedInDestination);
}
