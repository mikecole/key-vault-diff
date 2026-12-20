using AwesomeAssertions;
using Azure.Security.KeyVault.Certificates;
using cole.key_vault_diff.Secret;

namespace cole.key_vault_diff.Tests.Secret;

public class SecretDiffEngineTests : SecretsTestBase
{
    [Fact]
    public async Task GetDiff_DisplaysAdds_WhenDoNotExistInDestination()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.SourceClient.SetSecretAsync("Bar", "bar");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Foo", DiffOperation.Add), new("Bar", DiffOperation.Add)
        });
    }

    [Fact]
    public async Task GetDiff_DisplaysDeletes_WhenDoNotExistInSource()
    {
        var vaults = await GetCleanVaults();

        await vaults.DestinationClient.SetSecretAsync("Foo", "foo");
        await vaults.DestinationClient.SetSecretAsync("Bar", "bar");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Foo", DiffOperation.Delete), new("Bar", DiffOperation.Delete)
        });
    }

    [Fact]
    public async Task GetDiff_DisplaysEquals_WhenSameInBoth()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.SourceClient.SetSecretAsync("Bar", "bar");
        await vaults.DestinationClient.SetSecretAsync("Foo", "foo");
        await vaults.DestinationClient.SetSecretAsync("Bar", "bar");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Foo", DiffOperation.Equals), new("Bar", DiffOperation.Equals)
        });
    }

    [Fact]
    public async Task GetDiff_DisplaysModify_WhenDifferentInBoth()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.SourceClient.SetSecretAsync("Bar", "bar");
        await vaults.DestinationClient.SetSecretAsync("Foo", "foo1");
        await vaults.DestinationClient.SetSecretAsync("Bar", "bar1");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Foo", DiffOperation.Modify), new("Bar", DiffOperation.Modify)
        });
    }

    [Fact]
    public async Task GetDiff_AggregatesAllOperationsInAlphabeticalOrderByName()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.SourceClient.SetSecretAsync("Bar", "bar1");
        await vaults.DestinationClient.SetSecretAsync("Bar", "bar2");
        await vaults.SourceClient.SetSecretAsync("Baz", "baz");
        await vaults.DestinationClient.SetSecretAsync("Baz", "baz");
        await vaults.DestinationClient.SetSecretAsync("Quz", "bar2");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should()
            .BeEquivalentTo(
                new List<SecretDiffResult>
                {
                    new("Bar", DiffOperation.Modify),
                    new("Baz", DiffOperation.Equals),
                    new("Foo", DiffOperation.Add),
                    new("Quz", DiffOperation.Delete)
                }, options => options.WithStrictOrdering());
    }

    // Key Vault secret names are case-insensitive: "Foo" and "foo" are the same secret.
    [Theory]
    [InlineData("foo", "Equals")]
    [InlineData("different", "Modify")]
    public async Task GetDiff_MatchesNamesCaseInsensitively(string destinationValue, string expected)
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.DestinationClient.SetSecretAsync("foo", destinationValue);

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Foo", Enum.Parse<DiffOperation>(expected))
        });
    }

    [Fact]
    public async Task GetDiff_DoesNotReportCaseOnlyDifferenceAsAddAndDelete()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Connection-String", "a");
        await vaults.DestinationClient.SetSecretAsync("CONNECTION-STRING", "b");
        await vaults.SourceClient.SetSecretAsync("Only-In-Source", "c");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Connection-String", DiffOperation.Modify),
            new("Only-In-Source", DiffOperation.Add)
        });
    }

    // Key Vault refuses to read the value of a disabled secret, so it can't be compared or copied.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task GetDiff_ReportsDisabled_WhenInBothAndDisabledInEither(bool disableSource, bool disableDestination)
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await vaults.DestinationClient.SetSecretAsync("Foo", "foo");
        if (disableSource)
        {
            await Disable(vaults.SourceClient, "Foo");
        }

        if (disableDestination)
        {
            await Disable(vaults.DestinationClient, "Foo");
        }

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult> { new("Foo", DiffOperation.Disabled) });
    }

    [Fact]
    public async Task GetDiff_ReportsDisabled_WhenOnlyInSourceAndDisabled()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Foo", "foo");
        await Disable(vaults.SourceClient, "Foo");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult> { new("Foo", DiffOperation.Disabled) });
    }

    [Fact]
    public async Task GetDiff_ReportsDelete_WhenOnlyInDestinationAndDisabled()
    {
        var vaults = await GetCleanVaults();

        await vaults.DestinationClient.SetSecretAsync("Foo", "foo");
        await Disable(vaults.DestinationClient, "Foo");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult> { new("Foo", DiffOperation.Delete) });
    }

    [Fact]
    public async Task GetDiff_StillComparesOtherSecrets_WhenOneIsDisabled()
    {
        var vaults = await GetCleanVaults();

        await vaults.SourceClient.SetSecretAsync("Disabled", "x");
        await vaults.DestinationClient.SetSecretAsync("Disabled", "x");
        await Disable(vaults.SourceClient, "Disabled");
        await vaults.SourceClient.SetSecretAsync("Same", "a");
        await vaults.DestinationClient.SetSecretAsync("Same", "a");
        await vaults.SourceClient.SetSecretAsync("Changed", "a");
        await vaults.DestinationClient.SetSecretAsync("Changed", "b");

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEquivalentTo(new List<SecretDiffResult>
        {
            new("Changed", DiffOperation.Modify),
            new("Disabled", DiffOperation.Disabled),
            new("Same", DiffOperation.Equals)
        }, options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetDiff_DoesNotIncludeManagedSecrets(bool certificateInSource)
    {
        var vaults = await GetCleanVaults();

        var certificateVault = certificateInSource ? vaults.SourceClient : vaults.DestinationClient;
        var certificateClient = GetKeyVaultCertificateClient(certificateVault.VaultUri);

        var certificatePolicy = new CertificatePolicy("Self", "CN=example.com")
        {
            KeyType = CertificateKeyType.Ec,
            KeyCurveName = CertificateKeyCurveName.P256,
            Exportable = true,
            ContentType = CertificateContentType.Pkcs12,
            ValidityInMonths = 12
        };

        //Creating a certificate will also create a managed secret
        var foo = await certificateClient.StartCreateCertificateAsync("test-cert", certificatePolicy, true);
        await foo.WaitForCompletionAsync();

        var sut = new SecretDiffEngine();
        var result = await sut.GetDiff(vaults.SourceClient, vaults.DestinationClient);

        result.Should().BeEmpty();
    }

    private static async Task Disable(Azure.Security.KeyVault.Secrets.SecretClient client, string name)
    {
        var secret = await client.GetSecretAsync(name);
        secret.Value.Properties.Enabled = false;
        await client.UpdateSecretPropertiesAsync(secret.Value.Properties);
    }
}
