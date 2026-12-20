using Azure.Core;
using Azure.Identity;
using cole.key_vault_diff.Secret;
using Microsoft.Extensions.DependencyInjection;

namespace cole.key_vault_diff;

public static class ServiceRegistration
{
    public static void AddServices(IServiceCollection services)
    {
        services.AddSingleton<TokenCredential>(_ => new DefaultAzureCredential());
        services.AddTransient<IConsoleWrapper, ConsoleWrapper>();
        services.AddTransient<ISecretClientFactory, SecretClientFactory>();
        services.AddTransient<ISecretDiffEngine, SecretDiffEngine>();
        services.AddTransient<ISecretWriter, SecretWriter>();
    }
}
