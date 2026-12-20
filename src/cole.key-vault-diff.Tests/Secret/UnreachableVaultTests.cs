using AwesomeAssertions;
using Azure.Core;
using Azure.Security.KeyVault.Secrets;
using cole.key_vault_diff.Secret;
using cole.key_vault_diff.Tests.Utility;
using Moq;

namespace cole.key_vault_diff.Tests.Secret;

/// <summary>
/// Runs the real diff engine against a vault address that refuses connections, so the command sees
/// the exception Azure.Core really throws after its retries, not a hand-made one.
/// </summary>
public class UnreachableVaultTests
{
    [Fact]
    public async Task RunAsync_ExplainsUnreachableVault()
    {
        var options = new SecretClientOptions
        {
            Retry = { MaxRetries = 2, Delay = TimeSpan.FromMilliseconds(10), Mode = RetryMode.Fixed }
        };
        var unreachable = new SecretClient(new Uri("https://127.0.0.1:1/"), new NoopCredential(), options);

        var factory = new Mock<ISecretClientFactory>();
        factory.Setup(f => f.Create(It.IsAny<string>())).Returns(unreachable);
        var console = new ConsoleWrapperStub();

        var sut = new SecretCommand(new SecretDiffEngine(), console, new SecretWriter(), factory.Object)
        {
            Source = "source",
            Destination = "destination"
        };

        var exitCode = await sut.RunAsync();

        exitCode.Should().Be(ExitCodes.Error);
        console.GetError().Should().StartWith(
            "Couldn't reach Key Vault. Check the vault names and any firewall or network rules." +
            Environment.NewLine + "Details: ");
    }
}
