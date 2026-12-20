using AwesomeAssertions;
using Azure;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using cole.key_vault_diff.Secret;
using cole.key_vault_diff.Tests.Utility;
using Moq;

namespace cole.key_vault_diff.Tests.Secret;

public class SecretCommandTests
{
    private readonly ConsoleWrapperStub _consoleWrapper = new();
    private readonly Mock<ISecretDiffEngine> _secretDiffEngine = new();
    private readonly Mock<ISecretWriter> _secretWriter = new();
    private readonly Mock<ISecretClientFactory> _clientFactory = new();
    private readonly SecretClient _sourceClient = CreateClient("source");
    private readonly SecretClient _destinationClient = CreateClient("destination");
    private readonly SecretCommand _sut;

    public SecretCommandTests()
    {
        _clientFactory.Setup(f => f.Create("source")).Returns(_sourceClient);
        _clientFactory.Setup(f => f.Create("destination")).Returns(_destinationClient);

        SetDiffResults(new List<SecretDiffResult>());

        _secretWriter
            .Setup(m => m.CreateSecret(It.IsAny<SecretClient>(), It.IsAny<SecretClient>(), It.IsAny<string>()))
            .ReturnsAsync((SecretClient _, SecretClient _, string name) => SecretWriteResult.Copied(name));

        _sut = new SecretCommand(_secretDiffEngine.Object, _consoleWrapper, _secretWriter.Object,
            _clientFactory.Object)
        {
            Source = "source",
            Destination = "destination"
        };

        _consoleWrapper.ConsoleKeyQueue.Add(ConsoleKey.Q);
    }

    [Fact]
    public async Task RunAsync_ShowsComparingMessage()
    {
        await _sut.RunAsync();
        _consoleWrapper.GetOutput().Should().StartWith("Comparing key vault secrets...");
    }

    [Fact]
    public async Task RunAsync_ShowsMessage_WhenNoResultsToCompare()
    {
        await _sut.RunAsync();
        _consoleWrapper.GetOutput().Should().Contain("There are no items to compare.");
    }

    [Fact]
    public async Task RunAsync_ShowsOutput_WhenRun()
    {
        SetDiffResults(new List<SecretDiffResult>
        {
            new("Add", DiffOperation.Add),
            new("Delete", DiffOperation.Delete),
            new("Equals", DiffOperation.Equals),
            new("Modify", DiffOperation.Modify)
        });

        await _sut.RunAsync();
        _consoleWrapper.GetOutput().Should().Contain(@"Add     +
Delete  -
Equals  =
Modify  ~");
    }

    [Fact]
    public async Task RunAsync_ShowsAddOption_WhenAddsExist()
    {
        SetDiffResults(new List<SecretDiffResult> { new("Add", DiffOperation.Add) });

        await _sut.RunAsync();

        _consoleWrapper.GetOutput().Should().Contain("[A] Add all new secrets to destination.vault.azure.net");
    }

    [Fact]
    public async Task RunAsync_HidesAddOption_WhenAddsDoNotExist()
    {
        SetDiffResults(new List<SecretDiffResult> { new("Delete", DiffOperation.Delete) });

        await _sut.RunAsync();

        _consoleWrapper.GetOutput().Should().NotContain("[A] Add all new secrets to destination.vault.azure.net");
    }

    [Fact]
    public async Task RunAsync_QuitsWithMessage_WithQInput()
    {
        SetDiffResults(new List<SecretDiffResult> { new("Delete", DiffOperation.Delete) });

        await _sut.RunAsync();

        _consoleWrapper.GetOutput().Should().EndWith("Quitting...");
    }

    [Fact]
    public async Task RunAsync_QuitsWithMessage_WithUnexpectedInput()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.B };

        SetDiffResults(new List<SecretDiffResult> { new("Delete", DiffOperation.Delete) });

        await _sut.RunAsync();

        _consoleWrapper.GetOutput().Should().EndWith("Unrecognized. Quitting...");
    }

    [Fact]
    public async Task RunAsync_CreatesNewWithMessage_WithAInput()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A, ConsoleKey.Q };

        SetDiffResults(new List<SecretDiffResult> { new("Foo", DiffOperation.Add), new("Bar", DiffOperation.Add) });

        await _sut.RunAsync();

        _secretWriter.Verify(m => m.CreateSecret(_sourceClient, _destinationClient, "Foo"));
        _secretWriter.Verify(m => m.CreateSecret(_sourceClient, _destinationClient, "Bar"));

        var consoleOutput = _consoleWrapper.GetOutput();
        consoleOutput.Should().Contain("Writing Foo...");
        consoleOutput.Should().Contain("Writing Bar...");
    }

    [Fact]
    public async Task RunAsync_CopiesOnlyAddedSecrets_WithAInput()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A, ConsoleKey.Q };

        SetDiffResults(new List<SecretDiffResult>
        {
            new("Added", DiffOperation.Add),
            new("Deleted", DiffOperation.Delete),
            new("Same", DiffOperation.Equals),
            new("Changed", DiffOperation.Modify),
            new("Unreadable", DiffOperation.Disabled)
        });

        await _sut.RunAsync();

        _secretWriter.Verify(m => m.CreateSecret(It.IsAny<SecretClient>(), It.IsAny<SecretClient>(), "Added"),
            Times.Once);
        _secretWriter.VerifyNoOtherCalls();

        var consoleOutput = _consoleWrapper.GetOutput();
        consoleOutput.Should().Contain("Writing Added...");
        consoleOutput.Should().NotContain("Writing Deleted...");
        consoleOutput.Should().NotContain("Writing Same...");
        consoleOutput.Should().NotContain("Writing Changed...");
        consoleOutput.Should().NotContain("Writing Unreadable...");
    }

    [Fact]
    public async Task RunAsync_ShowsDiffAgainWithSameClients_AfterCopying()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A, ConsoleKey.A, ConsoleKey.Q };

        SetDiffResults(new List<SecretDiffResult> { new("Foo", DiffOperation.Add) });

        await _sut.RunAsync();

        _secretDiffEngine.Verify(m => m.GetDiff(_sourceClient, _destinationClient), Times.Exactly(3));
        _clientFactory.Verify(f => f.Create("source"), Times.Once);
        _clientFactory.Verify(f => f.Create("destination"), Times.Once);
        _consoleWrapper.GetOutput().Should().EndWith("Quitting...");
    }

    [Fact]
    public async Task RunAsync_ShowsCopySummary_WithAInput()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A, ConsoleKey.Q };

        SetDiffResults(new List<SecretDiffResult> { new("Foo", DiffOperation.Add), new("Bar", DiffOperation.Add) });

        await _sut.RunAsync();

        _consoleWrapper.GetOutput().Should().Contain("Copied 2 of 2 new secrets.");
    }

    [Fact]
    public async Task RunAsync_ContinuesCopying_WhenSecretIsSoftDeletedInDestination()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A, ConsoleKey.Q };

        SetDiffResults(new List<SecretDiffResult>
        {
            new("A", DiffOperation.Add),
            new("B", DiffOperation.Add),
            new("C", DiffOperation.Add)
        });

        _secretWriter
            .Setup(m => m.CreateSecret(It.IsAny<SecretClient>(), It.IsAny<SecretClient>(), "B"))
            .ReturnsAsync(SecretWriteResult.SoftDeletedInDestination("B"));

        await _sut.RunAsync();

        _secretWriter.Verify(m => m.CreateSecret(_sourceClient, _destinationClient, "A"));
        _secretWriter.Verify(m => m.CreateSecret(_sourceClient, _destinationClient, "C"));

        var output = _consoleWrapper.GetOutput();
        output.Should().Contain("Skipped B: B is soft-deleted in the destination; recover or purge it first.");
        output.Should().Contain("Copied 2 of 3 new secrets. 1 skipped: B");
    }

    [Fact]
    public async Task RunAsync_ShowsDisabledMarkerAndLegend_WhenDisabledExist()
    {
        SetDiffResults(new List<SecretDiffResult>
        {
            new("Disabled", DiffOperation.Disabled),
            new("Same", DiffOperation.Equals)
        });

        await _sut.RunAsync();

        var output = _consoleWrapper.GetOutput();
        output.Should().Contain(@"Disabled  !
Same      =");
        output.Should().Contain("! = disabled: its value can't be read, so it isn't compared or copied.");
    }

    [Fact]
    public async Task RunAsync_HidesDisabledLegend_WhenNoneDisabled()
    {
        SetDiffResults(new List<SecretDiffResult> { new("Same", DiffOperation.Equals) });

        await _sut.RunAsync();

        _consoleWrapper.GetOutput().Should().NotContain("! = disabled");
    }

    [Fact]
    public async Task RunAsync_ReturnsNoDifferences_WhenNothingToCompare()
    {
        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.NoDifferences);
    }

    [Fact]
    public async Task RunAsync_ReturnsNoDifferences_WhenAllSecretsMatch()
    {
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Equals), new("B", DiffOperation.Equals) });

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.NoDifferences);
    }

    [Theory]
    [InlineData(DiffOperation.Add)]
    [InlineData(DiffOperation.Delete)]
    [InlineData(DiffOperation.Modify)]
    [InlineData(DiffOperation.Disabled)]
    public async Task RunAsync_ReturnsDifferencesFound_WhenAnySecretDiffers(DiffOperation operation)
    {
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Equals), new("B", operation) });

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.DifferencesFound);
    }

    [Fact]
    public async Task RunAsync_ReturnsDifferencesFound_WithUnexpectedInput()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.X };
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Add) });

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.DifferencesFound);
    }

    [Fact]
    public async Task RunAsync_ReturnsCodeForLatestDiff_AfterCopying()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A, ConsoleKey.Q };
        _secretDiffEngine.SetupSequence(m => m.GetDiff(_sourceClient, _destinationClient))
            .ReturnsAsync(new List<SecretDiffResult> { new("A", DiffOperation.Add) })
            .ReturnsAsync(new List<SecretDiffResult> { new("A", DiffOperation.Equals) });

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.NoDifferences);
    }

    [Fact]
    public async Task RunAsync_PrintsDiffWithoutPrompting_WithNoPrompt()
    {
        _sut.NoPrompt = true;
        _consoleWrapper.ConsoleKeyQueue.Clear();
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Add) });

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.DifferencesFound);
        var output = _consoleWrapper.GetOutput();
        output.Should().Contain("A  +");
        output.Should().NotContain("Options:");
        _secretWriter.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RunAsync_PrintsDiffWithoutPrompting_WhenInputIsRedirected()
    {
        _consoleWrapper.IsInputRedirected = true;
        _consoleWrapper.ConsoleKeyQueue.Clear();
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Equals) });

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.NoDifferences);
        var output = _consoleWrapper.GetOutput();
        output.Should().Contain("A  =");
        output.Should().NotContain("Options:");
    }

    [Fact]
    public async Task RunAsync_ExplainsSignInFailure()
    {
        _secretDiffEngine.Setup(m => m.GetDiff(_sourceClient, _destinationClient))
            .ThrowsAsync(new CredentialUnavailableException("DefaultAzureCredential failed to retrieve a token."));

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.Error);
        _consoleWrapper.GetError().Should().Be(
            "Couldn't sign in to Azure. Sign in (for example with `az login`) and try again." + Environment.NewLine +
            "Details: DefaultAzureCredential failed to retrieve a token." + Environment.NewLine);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    public async Task RunAsync_ExplainsAccessDenied(int status)
    {
        _secretDiffEngine.Setup(m => m.GetDiff(_sourceClient, _destinationClient))
            .ThrowsAsync(new RequestFailedException(status, "Caller is not authorized.\nStatus: 403 (Forbidden)"));

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.Error);
        _consoleWrapper.GetError().Should().Be(
            $"Key Vault denied access (status {status}). The signed-in identity needs permission to list and get " +
            "secrets in both vaults." + Environment.NewLine +
            "Details: Caller is not authorized." + Environment.NewLine);
    }

    [Fact]
    public async Task RunAsync_ExplainsOtherServiceErrors()
    {
        _secretDiffEngine.Setup(m => m.GetDiff(_sourceClient, _destinationClient))
            .ThrowsAsync(new RequestFailedException(500, "Internal error"));

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.Error);
        _consoleWrapper.GetError().Should().StartWith("Key Vault returned an error (status 500).");
    }

    [Fact]
    public async Task RunAsync_ExplainsSignInFailure_WhenCopying()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A };
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Add) });
        _secretWriter
            .Setup(m => m.CreateSecret(It.IsAny<SecretClient>(), It.IsAny<SecretClient>(), "A"))
            .ThrowsAsync(new AuthenticationFailedException("Token expired"));

        var exitCode = await _sut.RunAsync();

        exitCode.Should().Be(ExitCodes.Error);
        _consoleWrapper.GetError().Should().StartWith("Couldn't sign in to Azure.");
    }

    [Fact]
    public async Task RunAsync_Throws_ForUndefinedDiffOperation()
    {
        SetDiffResults(new List<SecretDiffResult> { new("A", (DiffOperation)99) });

        var act = () => _sut.RunAsync();

        (await act.Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("operation");
    }

    [Fact]
    public async Task RunAsync_Throws_ForUndefinedWriteStatus()
    {
        _consoleWrapper.ConsoleKeyQueue = new List<ConsoleKey> { ConsoleKey.A };
        SetDiffResults(new List<SecretDiffResult> { new("A", DiffOperation.Add) });
        _secretWriter
            .Setup(m => m.CreateSecret(It.IsAny<SecretClient>(), It.IsAny<SecretClient>(), "A"))
            .ReturnsAsync(new SecretWriteResult("A", (SecretWriteStatus)99));

        var act = () => _sut.RunAsync();

        (await act.Should().ThrowAsync<ArgumentOutOfRangeException>()).WithParameterName("result");
    }

    [Theory]
    [InlineData(null, "destination", "Source")]
    [InlineData("", "destination", "Source")]
    [InlineData(" ", "destination", "Source")]
    [InlineData("source", null, "Destination")]
    [InlineData("source", "", "Destination")]
    [InlineData("source", " ", "Destination")]
    public async Task RunAsync_Throws_WhenVaultNameMissing(string? source, string? destination, string parameter)
    {
        _sut.Source = source;
        _sut.Destination = destination;

        var act = () => _sut.RunAsync();

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName(parameter);
        _clientFactory.VerifyNoOtherCalls();
    }

    private void SetDiffResults(List<SecretDiffResult> results)
    {
        _secretDiffEngine.Setup(mock => mock.GetDiff(_sourceClient, _destinationClient)).ReturnsAsync(results);
    }

    private static SecretClient CreateClient(string vaultName)
    {
        return new SecretClient(SecretClientFactory.GetVaultUri(vaultName), new NoopCredential());
    }
}
