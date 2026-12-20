using System.Diagnostics.CodeAnalysis;

namespace cole.key_vault_diff;

public interface IConsoleWrapper
{
    bool IsInputRedirected { get; }
    ConsoleKeyInfo ReadKey();
    void Write(string? value);
    void WriteLine(string? value);
    void WriteLine();
    void WriteError(string value);
}

public class ConsoleWrapper : IConsoleWrapper
{
    public bool IsInputRedirected => Console.IsInputRedirected;

    [ExcludeFromCodeCoverage(Justification = "Console.ReadKey needs an interactive terminal, which test runs don't have.")]
    public ConsoleKeyInfo ReadKey()
    {
        return Console.ReadKey(true);
    }

    public void Write(string? value)
    {
        Console.Write(value);
    }

    public void WriteLine(string? value)
    {
        Console.WriteLine(value);
    }

    public void WriteLine()
    {
        Console.WriteLine();
    }

    public void WriteError(string value)
    {
        Console.Error.WriteLine(value);
    }
}
