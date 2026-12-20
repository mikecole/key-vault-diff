using AwesomeAssertions;
using Azure.Identity;
using cole.key_vault_diff.Secret;

namespace cole.key_vault_diff.Tests.Secret;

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
