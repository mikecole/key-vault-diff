using System.Collections.Concurrent;
using Azure.Core;
using Azure.Identity;

namespace cole.key_vault_diff.Secret;

/// <summary>
/// Hands out one <see cref="DefaultAzureCredential"/> per authority host, so tokens are cached and
/// reused when both vaults are in the same cloud.
/// </summary>
public class DefaultAzureCredentialProvider : ICredentialProvider
{
    private readonly TokenCredential _default = new DefaultAzureCredential();
    private readonly ConcurrentDictionary<Uri, TokenCredential> _byAuthority = new();

    public TokenCredential GetCredential(Uri? authorityHost)
    {
        return authorityHost is null
            ? _default
            : _byAuthority.GetOrAdd(authorityHost,
                host => new DefaultAzureCredential(new DefaultAzureCredentialOptions { AuthorityHost = host }));
    }
}
