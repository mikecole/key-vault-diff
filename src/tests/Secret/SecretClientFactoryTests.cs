using Azure.Core;
using Azure.Identity;
using cole.key_vault_diff.Secret;
using FluentAssertions;
using Moq;
using tests.Utility;

namespace tests.Secret;

public class SecretClientFactoryTests
{
    [Theory]
    [InlineData("myvault", "https://myvault.vault.azure.net/")]
    [InlineData("kv-prod-01", "https://kv-prod-01.vault.azure.net/")]
    public void GetVaultUri_BuildsPublicCloudUri_FromName(string vault, string expected)
    {
        SecretClientFactory.GetVaultUri(vault).Should().Be(new Uri(expected));
    }

    [Theory]
    [InlineData("https://gov.vault.usgovcloudapi.net/", "https://gov.vault.usgovcloudapi.net/")]
    [InlineData("https://cn.vault.azure.cn", "https://cn.vault.azure.cn/")]
    [InlineData("https://localhost:8443/", "https://localhost:8443/")]
    public void GetVaultUri_KeepsFullUri(string vault, string expected)
    {
        SecretClientFactory.GetVaultUri(vault).Should().Be(new Uri(expected));
    }

    [Theory]
    [InlineData("gov.vault.usgovcloudapi.net", "https://gov.vault.usgovcloudapi.net/")]
    [InlineData("cn.vault.azure.cn", "https://cn.vault.azure.cn/")]
    public void GetVaultUri_AddsScheme_ToHostName(string vault, string expected)
    {
        SecretClientFactory.GetVaultUri(vault).Should().Be(new Uri(expected));
    }

    public static TheoryData<string, Uri?> AuthorityHosts => new()
    {
        { "https://myvault.vault.azure.net/", null },
        { "https://gov.vault.usgovcloudapi.net/", AzureAuthorityHosts.AzureGovernment },
        { "https://cn.vault.azure.cn/", AzureAuthorityHosts.AzureChina },
        { "https://localhost:8443/", null }
    };

    [Theory]
    [MemberData(nameof(AuthorityHosts))]
    public void GetAuthorityHost_MatchesVaultCloud(string vaultUri, Uri? expected)
    {
        SecretClientFactory.GetAuthorityHost(new Uri(vaultUri)).Should().Be(expected);
    }

    [Fact]
    public void Create_ReturnsClientForVault()
    {
        var credentials = new Mock<ICredentialProvider>();
        credentials.Setup(c => c.GetCredential(It.IsAny<Uri?>())).Returns(new NoopCredentials());
        var sut = new SecretClientFactory(credentials.Object);

        var client = sut.Create("myvault");

        client.VaultUri.Should().Be(new Uri("https://myvault.vault.azure.net/"));
        credentials.Verify(c => c.GetCredential(null));
    }

    [Fact]
    public void Create_UsesCredentialForVaultCloud()
    {
        var credentials = new Mock<ICredentialProvider>();
        credentials.Setup(c => c.GetCredential(It.IsAny<Uri?>())).Returns(new NoopCredentials());
        var sut = new SecretClientFactory(credentials.Object);

        var client = sut.Create("gov.vault.usgovcloudapi.net");

        client.VaultUri.Should().Be(new Uri("https://gov.vault.usgovcloudapi.net/"));
        credentials.Verify(c => c.GetCredential(AzureAuthorityHosts.AzureGovernment));
    }
}

public class DefaultAzureCredentialProviderTests
{
    [Fact]
    public void GetCredential_ReturnsDefaultAzureCredential()
    {
        new DefaultAzureCredentialProvider().GetCredential(null).Should().BeOfType<DefaultAzureCredential>();
    }

    [Fact]
    public void GetCredential_SharesOneCredentialPerAuthority()
    {
        var sut = new DefaultAzureCredentialProvider();

        var publicCloud = sut.GetCredential(null);
        var government = sut.GetCredential(AzureAuthorityHosts.AzureGovernment);

        sut.GetCredential(null).Should().BeSameAs(publicCloud);
        sut.GetCredential(AzureAuthorityHosts.AzureGovernment).Should().BeSameAs(government);
        government.Should().NotBeSameAs(publicCloud);
    }
}
