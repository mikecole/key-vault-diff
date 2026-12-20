using System.Diagnostics;
using cole.key_vault_diff;
using FluentAssertions;

namespace tests;

/// <summary>
/// Runs the built tool as a separate process, to check what Program.cs hands back to the shell.
/// </summary>
public class ProgramTests
{
    [Fact]
    public async Task ExitsWithErrorCode_WhenRequiredOptionMissing()
    {
        var (exitCode, error) = await RunTool("secret", "-s", "only-source");

        exitCode.Should().Be(ExitCodes.Error);
        error.Should().Contain("Option '--destination' is required.");
    }

    [Fact]
    public async Task ExitsWithNoDifferencesCode_ForHelp()
    {
        var (exitCode, _) = await RunTool("--help");

        exitCode.Should().Be(ExitCodes.NoDifferences);
    }

    private static async Task<(int ExitCode, string Error)> RunTool(params string[] args)
    {
        var toolPath = Path.Combine(AppContext.BaseDirectory, "cole.key-vault-diff.dll");
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true
        };
        startInfo.ArgumentList.Add(toolPath);
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync(new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token);

        await output;
        return (process.ExitCode, await error);
    }
}
