using Azure.Security.KeyVault.Secrets;
using DotMake.CommandLine;

namespace cole.key_vault_diff.Secret;

[CliCommand(Description = "Performs a diff on Key Vault secrets", Parent = typeof(RootCommand))]
public class SecretCommand
{
    private readonly ISecretClientFactory _clientFactory;
    private readonly IConsoleWrapper _consoleWrapper;
    private readonly ISecretDiffEngine _engine;
    private readonly ISecretWriter _secretWriter;

    public SecretCommand(ISecretDiffEngine engine, IConsoleWrapper consoleWrapper, ISecretWriter secretWriter,
        ISecretClientFactory clientFactory)
    {
        _engine = engine;
        _consoleWrapper = consoleWrapper;
        _secretWriter = secretWriter;
        _clientFactory = clientFactory;
    }

    [CliOption(Description = "Source Key Vault: a name, or a URI or host name for other Azure clouds", Required = true)]
    public string? Source { get; set; }

    [CliOption(Description = "Destination Key Vault: a name, or a URI or host name for other Azure clouds", Required = true)]
    public string? Destination { get; set; }

    [CliOption(Description = "Print the differences and exit without prompting. Implied when input is redirected.")]
    public bool NoPrompt { get; set; }

    /// <returns>An <see cref="ExitCodes"/> value for the last diff shown.</returns>
    public async Task<int> RunAsync()
    {
        if (string.IsNullOrWhiteSpace(Source))
        {
            throw new ArgumentNullException(nameof(Source));
        }

        if (string.IsNullOrWhiteSpace(Destination))
        {
            throw new ArgumentNullException(nameof(Destination));
        }

        var source = _clientFactory.Create(Source);
        var destination = _clientFactory.Create(Destination);

        try
        {
            return await CompareAndPrompt(source, destination);
        }
        catch (Exception e) when (FriendlyErrors.TryDescribe(e, out var message))
        {
            _consoleWrapper.WriteError(message);
            return ExitCodes.Error;
        }
    }

    private async Task<int> CompareAndPrompt(SecretClient source, SecretClient destination)
    {
        // Show the diff, then act on the user's choice. Copying shows the updated diff again;
        // any other choice ends the command. Without a prompt, the diff is shown once.
        while (true)
        {
            _consoleWrapper.WriteLine("Comparing key vault secrets...");

            var results = await _engine.GetDiff(source, destination);

            if (!results.Any())
            {
                _consoleWrapper.WriteLine("There are no items to compare.");
                return ExitCodes.NoDifferences;
            }

            ShowResults(results);

            var exitCode = results.All(r => r.Operation == DiffOperation.Equals)
                ? ExitCodes.NoDifferences
                : ExitCodes.DifferencesFound;

            if (NoPrompt || _consoleWrapper.IsInputRedirected)
            {
                return exitCode;
            }

            ShowOptions(results, destination);

            switch (_consoleWrapper.ReadKey().Key)
            {
                case ConsoleKey.Q:
                    _consoleWrapper.Write("Quitting...");
                    return exitCode;
                case ConsoleKey.A:
                    await CopyNewSecrets(results, source, destination);
                    break;
                default:
                    _consoleWrapper.Write("Unrecognized. Quitting...");
                    return exitCode;
            }
        }
    }

    private void ShowResults(List<SecretDiffResult> results)
    {
        var maxKeyNameLength = results
            .Select(c => c.KeyName.Length)
            .Max();

        foreach (var result in results)
        {
            _consoleWrapper.Write(result.KeyName.PadRight(maxKeyNameLength + 2));
            _consoleWrapper.Write(Marker(result.Operation));
            _consoleWrapper.WriteLine();
        }

        if (results.Any(r => r.Operation == DiffOperation.Disabled))
        {
            _consoleWrapper.WriteLine("! = disabled: its value can't be read, so it isn't compared or copied.");
        }
    }

    private void ShowOptions(List<SecretDiffResult> results, SecretClient destination)
    {
        _consoleWrapper.WriteLine("Options:");

        if (results.Any(r => r.Operation == DiffOperation.Add))
        {
            _consoleWrapper.WriteLine($"[A] Add all new secrets to {destination.VaultUri.Host}");
        }

        _consoleWrapper.WriteLine("[Q] Quit");
    }

    private async Task CopyNewSecrets(List<SecretDiffResult> results, SecretClient source, SecretClient destination)
    {
        _consoleWrapper.WriteLine("Adding...");
        var toAdd = results.Where(r => r.Operation == DiffOperation.Add).ToList();
        var skipped = new List<string>();

        foreach (var secret in toAdd)
        {
            _consoleWrapper.WriteLine($"Writing {secret.KeyName}...");

            var writeResult = await _secretWriter.CreateSecret(source, destination, secret.KeyName);

            if (!writeResult.Succeeded)
            {
                skipped.Add(secret.KeyName);
                _consoleWrapper.WriteLine($"Skipped {secret.KeyName}: {DescribeFailure(writeResult)}");
            }
        }

        var summary = $"Copied {toAdd.Count - skipped.Count} of {toAdd.Count} new secrets.";
        if (skipped.Any())
        {
            summary += $" {skipped.Count} skipped: {string.Join(", ", skipped)}";
        }

        _consoleWrapper.WriteLine(summary);
    }

    private static string Marker(DiffOperation operation)
    {
        return operation switch
        {
            DiffOperation.Add => "+",
            DiffOperation.Delete => "-",
            DiffOperation.Equals => "=",
            DiffOperation.Modify => "~",
            DiffOperation.Disabled => "!",
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null)
        };
    }

    private static string DescribeFailure(SecretWriteResult result)
    {
        return result.Status switch
        {
            SecretWriteStatus.SoftDeletedInDestination =>
                $"{result.SecretName} is soft-deleted in the destination; recover or purge it first.",
            _ => throw new ArgumentOutOfRangeException(nameof(result), result.Status, null)
        };
    }
}
