using AwesomeAssertions;
using Azure.Security.KeyVault.Secrets;
using cole.key_vault_diff.Secret;
using cole.key_vault_diff.Tests.Utility;
using DotMake.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace cole.key_vault_diff.Tests;

/// <summary>
/// Runs the real command-line definition, as users invoke it, through the real service registration.
/// DotMake keeps its service provider in static state, so every test that runs the CLI lives in this
/// class (xUnit runs a class's tests one at a time) and sets the provider it needs.
/// </summary>
public class CliTests
{
    private static async Task<(int ExitCode, string Output, string Error)> Run(
        Action<IServiceCollection>? overrideServices, params string[] args)
    {
        var services = new ServiceCollection();
        ServiceRegistration.AddServices(services);
        overrideServices?.Invoke(services);
        Cli.Ext.SetServiceProvider(services.BuildServiceProvider());

        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = await Cli.RunAsync<RootCommand>(args, new CliSettings { Output = output, Error = error });
        return (exitCode, output.ToString(), error.ToString());
    }

    private static Task<(int ExitCode, string Output, string Error)> Run(params string[] args)
    {
        return Run(null, args);
    }

    [Fact]
    public async Task Help_ListsSecretCommand()
    {
        var (exitCode, output, _) = await Run("--help");

        exitCode.Should().Be(0);
        output.Should().MatchRegex(@"(?m)^\s+secret\s+Performs a diff on Key Vault secrets");
    }

    [Fact]
    public async Task Help_DescribesTool()
    {
        var (exitCode, output, _) = await Run("--help");

        exitCode.Should().Be(0);
        output.Should().Contain("Compares the contents of two Azure Key Vaults.");
    }

    [Fact]
    public async Task SecretHelp_ListsOptions()
    {
        var (exitCode, output, _) = await Run("secret", "--help");

        exitCode.Should().Be(0);
        output.Should().Contain("-s, --source <source>");
        output.Should().Contain("-d, --destination <destination>");
        output.Should().Contain("--no-prompt");
    }

    [Theory]
    [InlineData(new[] { "secret", "--destination", "b" }, "--source")]
    [InlineData(new[] { "secret", "-s", "a" }, "--destination")]
    public async Task Secret_FailsWhenRequiredOptionMissing(string[] args, string missingOption)
    {
        var (exitCode, _, error) = await Run(args);

        exitCode.Should().Be(ExitCodes.Error);
        error.Should().Contain($"Option '{missingOption}' is required.");
    }

    [Fact]
    public async Task Secret_ReturnsDifferencesFound_WithNoPrompt()
    {
        var engine = new Mock<ISecretDiffEngine>();
        engine.Setup(e => e.GetDiff(It.IsAny<SecretClient>(), It.IsAny<SecretClient>()))
            .ReturnsAsync(new List<SecretDiffResult> { new("Foo", DiffOperation.Modify) });
        var console = new ConsoleWrapperStub();

        var (exitCode, _, error) = await Run(services =>
            {
                services.AddTransient(_ => engine.Object);
                services.AddTransient<IConsoleWrapper>(_ => console);
            },
            "secret", "-s", "src-vault", "-d", "dst-vault", "--no-prompt");

        error.Should().BeEmpty();
        exitCode.Should().Be(ExitCodes.DifferencesFound);
        console.GetOutput().Should().Contain("Foo  ~");
    }

    [Fact]
    public async Task Secret_AcceptsVaultUrisForOtherClouds()
    {
        var engine = new Mock<ISecretDiffEngine>();
        engine.Setup(e => e.GetDiff(It.IsAny<SecretClient>(), It.IsAny<SecretClient>()))
            .ReturnsAsync(new List<SecretDiffResult>());
        var console = new ConsoleWrapperStub();

        var (exitCode, _, error) = await Run(services =>
            {
                services.AddTransient(_ => engine.Object);
                services.AddTransient<IConsoleWrapper>(_ => console);
            },
            "secret", "-s", "https://src.vault.usgovcloudapi.net/", "-d", "dst.vault.azure.cn", "--no-prompt");

        error.Should().BeEmpty();
        exitCode.Should().Be(ExitCodes.NoDifferences);
        engine.Verify(e => e.GetDiff(
            It.Is<SecretClient>(c => c.VaultUri == new Uri("https://src.vault.usgovcloudapi.net/")),
            It.Is<SecretClient>(c => c.VaultUri == new Uri("https://dst.vault.azure.cn/"))));
    }

    [Fact]
    public async Task UnknownCommand_Fails()
    {
        var (exitCode, _, error) = await Run("secrets", "-s", "a", "-d", "b");

        exitCode.Should().Be(ExitCodes.Error);
        error.Should().Contain("Unrecognized command or argument 'secrets'.");
    }

    [Theory]
    [InlineData("-s", "-d")]
    [InlineData("--source", "--destination")]
    public async Task Secret_RunsWithParsedVaultNames(string sourceOption, string destinationOption)
    {
        var engine = new Mock<ISecretDiffEngine>();
        engine.Setup(e => e.GetDiff(It.IsAny<SecretClient>(), It.IsAny<SecretClient>()))
            .ReturnsAsync(new List<SecretDiffResult>());
        var console = new ConsoleWrapperStub();

        var (exitCode, _, error) = await Run(services =>
            {
                services.AddTransient(_ => engine.Object);
                services.AddTransient<IConsoleWrapper>(_ => console);
            },
            "secret", sourceOption, "src-vault", destinationOption, "dst-vault");

        error.Should().BeEmpty();
        exitCode.Should().Be(0);
        engine.Verify(e => e.GetDiff(
            It.Is<SecretClient>(c => c.VaultUri == new Uri("https://src-vault.vault.azure.net/")),
            It.Is<SecretClient>(c => c.VaultUri == new Uri("https://dst-vault.vault.azure.net/"))));
        console.GetOutput().Should().Contain("There are no items to compare.");
    }
}
