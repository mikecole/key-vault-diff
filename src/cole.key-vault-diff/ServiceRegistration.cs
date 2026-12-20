using cole.key_vault_diff.Secret;
using Microsoft.Extensions.DependencyInjection;

namespace cole.key_vault_diff;

public static class ServiceRegistration
{
    public static void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ICredentialProvider, DefaultAzureCredentialProvider>();
        services.AddTransient<IConsoleWrapper, ConsoleWrapper>();
        services.AddTransient<ISecretClientFactory, SecretClientFactory>();
        services.AddTransient<ISecretDiffEngine, SecretDiffEngine>();
        services.AddTransient<ISecretWriter, SecretWriter>();
    }
}
