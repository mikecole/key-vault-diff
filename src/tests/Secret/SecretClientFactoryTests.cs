using cole.key_vault_diff.Secret;
using FluentAssertions;
using tests.Utility;

namespace tests.Secret;

public class SecretClientFactoryTests
{
    [Theory]
    [InlineData("myvault", "https://myvault.vault.azure.net/")]
    [InlineData("kv-prod-01", "https://kv-prod-01.vault.azure.net/")]
    public void GetVaultUri_BuildsPublicCloudUri(string vaultName, string expected)
    {
        SecretClientFactory.GetVaultUri(vaultName).Should().Be(new Uri(expected));
    }

    [Fact]
    public void Create_ReturnsClientForVault()
    {
        var sut = new SecretClientFactory(new NoopCredentials());

        var client = sut.Create("myvault");

        client.VaultUri.Should().Be(new Uri("https://myvault.vault.azure.net/"));
    }
}
