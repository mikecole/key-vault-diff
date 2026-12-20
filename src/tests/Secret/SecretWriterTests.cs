using cole.key_vault_diff.Secret;
using FluentAssertions;

namespace tests.Secret;

public class SecretWriterTests : SecretsTestBase
{
    [Fact]
    public async Task CreateSecret_CopiesValueToDestination()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");

        var sut = new SecretWriter();
        await sut.CreateSecret(vaults.SourceClient, vaults.DestinationClient, "Foo");

        var secret = await vaults.DestinationClient.GetSecretAsync("Foo");
        secret.Value.Value.Should().Be("foo");
    }

    [Fact]
    public async Task CreateSecret_ThrowsSecretSoftDeletedException_WhenNameIsSoftDeletedInDestination()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.DestinationClient.SetSecretAsync("Foo", "old");
        var deletion = await vaults.DestinationClient.StartDeleteSecretAsync("Foo");
        await deletion.WaitForCompletionAsync();

        var sut = new SecretWriter();
        var act = () => sut.CreateSecret(vaults.SourceClient, vaults.DestinationClient, "Foo");

        (await act.Should().ThrowAsync<SecretSoftDeletedException>())
            .Which.SecretName.Should().Be("Foo");
    }
}
