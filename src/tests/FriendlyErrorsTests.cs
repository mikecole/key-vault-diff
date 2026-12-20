using Azure;
using cole.key_vault_diff;
using FluentAssertions;

namespace tests;

public class FriendlyErrorsTests
{
    [Fact]
    public void TryDescribe_LeavesUnrelatedExceptionsAlone()
    {
        FriendlyErrors.TryDescribe(new InvalidOperationException("bug"), out _).Should().BeFalse();
    }

    [Fact]
    public void TryDescribe_LeavesAggregateExceptionsAlone_WhenNotTransportFailures()
    {
        var aggregate = new AggregateException(new RequestFailedException(0, "no response"),
            new InvalidOperationException("bug"));

        FriendlyErrors.TryDescribe(aggregate, out _).Should().BeFalse();
    }

    [Fact]
    public void TryDescribe_ExplainsUnreachableVault_WithoutRetries()
    {
        FriendlyErrors.TryDescribe(new RequestFailedException(0, "Name or service not known (x.vault.azure.net:443)"),
                out var message)
            .Should().BeTrue();

        message.Should().Be(
            "Couldn't reach Key Vault. Check the vault names and any firewall or network rules." +
            Environment.NewLine + "Details: Name or service not known (x.vault.azure.net:443)");
    }

    [Fact]
    public void TryDescribe_LeavesEmptyAggregateExceptionsAlone()
    {
        FriendlyErrors.TryDescribe(new AggregateException(), out _).Should().BeFalse();
    }
}
