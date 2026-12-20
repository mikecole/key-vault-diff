using AwesomeAssertions;
using Azure.Security.KeyVault.Secrets;
using cole.key_vault_diff.Secret;

namespace cole.key_vault_diff.Tests.Secret;

public class SecretWriterTests : SecretsTestBase
{
    [Fact]
    public async Task CreateSecret_CopiesValueToDestination()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");

        var sut = new SecretWriter();
        var result = await sut.CreateSecret(vaults.SourceClient, vaults.DestinationClient, "Foo");

        result.Should().Be(SecretWriteResult.Copied("Foo"));
        var secret = await vaults.DestinationClient.GetSecretAsync("Foo");
        secret.Value.Value.Should().Be("foo");
    }

    [Fact]
    public async Task CreateSecret_CopiesMetadataToDestination()
    {
        var vaults = await GetCleanVaults();

        var notBefore = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var expiresOn = new DateTimeOffset(2030, 6, 15, 12, 30, 0, TimeSpan.Zero);
        var source = new KeyVaultSecret("Foo", "foo")
        {
            Properties =
            {
                ContentType = "text/plain",
                NotBefore = notBefore,
                ExpiresOn = expiresOn,
                Tags = { ["env"] = "dev", ["owner"] = "team-a" }
            }
        };
        await vaults.SourceClient.SetSecretAsync(source);

        var sut = new SecretWriter();
        await sut.CreateSecret(vaults.SourceClient, vaults.DestinationClient, "Foo");

        var copied = (await vaults.DestinationClient.GetSecretAsync("Foo")).Value.Properties;
        copied.ContentType.Should().Be("text/plain");
        copied.NotBefore.Should().Be(notBefore);
        copied.ExpiresOn.Should().Be(expiresOn);
        copied.Tags.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["env"] = "dev",
            ["owner"] = "team-a"
        });
    }

    [Fact]
    public async Task CreateSecret_ReturnsSoftDeleted_WhenNameIsSoftDeletedInDestination()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.DestinationClient.SetSecretAsync("Foo", "old");
        var deletion = await vaults.DestinationClient.StartDeleteSecretAsync("Foo");
        await deletion.WaitForCompletionAsync();

        var sut = new SecretWriter();
        var result = await sut.CreateSecret(vaults.SourceClient, vaults.DestinationClient, "Foo");

        result.Should().Be(SecretWriteResult.SoftDeletedInDestination("Foo"));
        result.Succeeded.Should().BeFalse();
    }
}
