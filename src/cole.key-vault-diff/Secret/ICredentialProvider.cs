using Azure.Core;

namespace cole.key_vault_diff.Secret;

public interface ICredentialProvider
{
    /// <param name="authorityHost">
    /// The sign-in authority for the vault's cloud, or <see langword="null"/> for the default
    /// (public Azure, or <c>AZURE_AUTHORITY_HOST</c> when set).
    /// </param>
    TokenCredential GetCredential(Uri? authorityHost);
}
