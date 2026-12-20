using cole.key_vault_diff;
using FluentAssertions;

namespace tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public class ConsoleRedirectCollection
{
    public const string Name = "Redirects System.Console";
}

/// <summary>
/// Redirects the process-wide <see cref="Console.Out"/> and <see cref="Console.Error"/>, so these tests run on their own, not alongside others.
/// </summary>
[Collection(ConsoleRedirectCollection.Name)]
public class ConsoleWrapperTests : IDisposable
{
    private readonly TextWriter _originalError = Console.Error;
    private readonly TextWriter _originalOut = Console.Out;
    private readonly StringWriter _error = new();
    private readonly StringWriter _output = new();
    private readonly ConsoleWrapper _sut = new();

    public ConsoleWrapperTests()
    {
        Console.SetOut(_output);
        Console.SetError(_error);
    }

    public void Dispose()
    {
        Console.SetOut(_originalOut);
        Console.SetError(_originalError);
        _output.Dispose();
        _error.Dispose();
    }

    [Fact]
    public void Write_WritesWithoutNewLine()
    {
        _sut.Write("a");
        _sut.Write("b");

        _output.ToString().Should().Be("ab");
    }

    [Fact]
    public void WriteLine_WritesValueAndNewLine()
    {
        _sut.WriteLine("a");

        _output.ToString().Should().Be("a" + Environment.NewLine);
    }

    [Fact]
    public void WriteLine_WithoutValue_WritesNewLine()
    {
        _sut.WriteLine();

        _output.ToString().Should().Be(Environment.NewLine);
    }

    [Fact]
    public void WriteError_WritesToStandardError()
    {
        _sut.WriteError("oops");

        _error.ToString().Should().Be("oops" + Environment.NewLine);
        _output.ToString().Should().BeEmpty();
    }

    [Fact]
    public void IsInputRedirected_ReportsConsoleState()
    {
        _sut.IsInputRedirected.Should().Be(Console.IsInputRedirected);
    }
}
