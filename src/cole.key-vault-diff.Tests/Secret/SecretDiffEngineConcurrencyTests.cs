using AwesomeAssertions;
using Azure;
using Azure.Security.KeyVault.Secrets;
using cole.key_vault_diff.Secret;
using Moq;

namespace cole.key_vault_diff.Tests.Secret;

/// <summary>
/// Counts how many secret values the engine reads at the same time. lowkey-vault answers too quickly
/// to show this, so these tests use mocked clients whose reads take a little while.
/// </summary>
public class SecretDiffEngineConcurrencyTests
{
    private const int SharedSecrets = 40;

    private readonly object _lock = new();
    private int _inFlight;
    private int _maxInFlight;

    [Fact]
    public async Task GetDiff_LimitsConcurrentReads_ToDefault()
    {
        var sut = new SecretDiffEngine();

        var result = await sut.GetDiff(CreateClient(), CreateClient());

        result.Should().HaveCount(SharedSecrets).And.OnlyContain(r => r.Operation == DiffOperation.Equals);
        _maxInFlight.Should().BeGreaterThan(1, "reads should still run in parallel");
        _maxInFlight.Should().BeLessThanOrEqualTo(SecretDiffEngine.DefaultMaxConcurrentReads);
    }

    [Fact]
    public async Task GetDiff_LimitsConcurrentReads_ToConfiguredValue()
    {
        var sut = new SecretDiffEngine(maxConcurrentReads: 3);

        await sut.GetDiff(CreateClient(), CreateClient());

        _maxInFlight.Should().Be(3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_RejectsLimitBelowOne(int maxConcurrentReads)
    {
        var act = () => new SecretDiffEngine(maxConcurrentReads);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxConcurrentReads");
    }

    private SecretClient CreateClient()
    {
        var names = Enumerable.Range(0, SharedSecrets).Select(i => $"secret-{i:D2}").ToList();
        var client = new Mock<SecretClient>();

        client.Setup(c => c.GetPropertiesOfSecretsAsync(It.IsAny<CancellationToken>()))
            .Returns(AsyncPageable<SecretProperties>.FromPages(new[]
            {
                Page<SecretProperties>.FromValues(names.Select(n => new SecretProperties(n)).ToList(), null,
                    Mock.Of<Response>())
            }));

        // GetSecretAsync(name) binds to the overload with outContentType (Azure.Security.KeyVault.Secrets 4.8+).
        client.Setup(c => c.GetSecretAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<SecretContentType?>(),
                It.IsAny<CancellationToken>()))
            .Returns(async (string name, string _, SecretContentType? _, CancellationToken _) =>
            {
                lock (_lock)
                {
                    _inFlight++;
                    _maxInFlight = Math.Max(_maxInFlight, _inFlight);
                }

                await Task.Delay(20);

                lock (_lock)
                {
                    _inFlight--;
                }

                return Response.FromValue(new KeyVaultSecret(name, "same value"), Mock.Of<Response>());
            });

        return client.Object;
    }
}
