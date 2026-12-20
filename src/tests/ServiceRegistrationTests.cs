using Azure.Core;
using Azure.Identity;
using cole.key_vault_diff;
using cole.key_vault_diff.Secret;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace tests;

public class ServiceRegistrationTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        ServiceRegistration.AddServices(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void AddServices_CanCreateSecretCommand()
    {
        using var provider = BuildProvider();

        var command = ActivatorUtilities.CreateInstance<SecretCommand>(provider);

        command.Should().NotBeNull();
    }

    [Fact]
    public void AddServices_RegistersImplementations()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<IConsoleWrapper>().Should().BeOfType<ConsoleWrapper>();
        provider.GetRequiredService<ISecretClientFactory>().Should().BeOfType<SecretClientFactory>();
        provider.GetRequiredService<ISecretDiffEngine>().Should().BeOfType<SecretDiffEngine>();
        provider.GetRequiredService<ISecretWriter>().Should().BeOfType<SecretWriter>();
        provider.GetRequiredService<TokenCredential>().Should().BeOfType<DefaultAzureCredential>();
    }

    [Fact]
    public void AddServices_SharesOneCredential()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<TokenCredential>().Should()
            .BeSameAs(provider.GetRequiredService<TokenCredential>());
    }
}
