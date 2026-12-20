namespace cole.key_vault_diff;

/// <summary>
/// Process exit codes. They follow the convention of <c>terraform plan -detailed-exitcode</c>,
/// so the tool can be used as a drift check in scripts and CI.
/// </summary>
public static class ExitCodes
{
    /// <summary>The vaults match, or there was nothing to compare.</summary>
    public const int NoDifferences = 0;

    /// <summary>The tool failed, including invalid command-line arguments.</summary>
    public const int Error = 1;

    /// <summary>At least one secret was added, deleted, modified or couldn't be compared (disabled).</summary>
    public const int DifferencesFound = 2;
}
