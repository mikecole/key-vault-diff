namespace tests.Utility;

/// <summary>
/// Checks once, before any test in the collection runs, that the lowkey-vault container is reachable,
/// so a missing container fails with an actionable message instead of a connection error in every test.
/// </summary>
public class LowkeyVaultFixture : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        if (!await LowKeyManagementApi.IsAvailable())
        {
            throw new InvalidOperationException(
                $"lowkey-vault is not reachable at {LowKeyManagementApi.BaseUri}. " +
                "Start it from the repository root with `docker compose up -d` and run the tests again.");
        }
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }
}

[CollectionDefinition(Name)]
public class LowkeyVaultCollection : ICollectionFixture<LowkeyVaultFixture>
{
    public const string Name = "lowkey-vault Faked Tests";
}
