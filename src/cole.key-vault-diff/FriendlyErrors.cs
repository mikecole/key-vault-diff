using Azure;
using Azure.Identity;

namespace cole.key_vault_diff;

/// <summary>
/// Turns the Azure failures users commonly hit (not signed in, no permission, vault unreachable)
/// into a short explanation plus the first line of the service's own message.
/// </summary>
public static class FriendlyErrors
{
    public static bool TryDescribe(Exception exception, out string message)
    {
        var summary = exception switch
        {
            AuthenticationFailedException =>
                "Couldn't sign in to Azure. Sign in (for example with `az login`) and try again.",
            RequestFailedException { Status: 401 or 403 } e =>
                $"Key Vault denied access (status {e.Status}). The signed-in identity needs permission to list " +
                "and get secrets in both vaults.",
            RequestFailedException { Status: 0 } or AggregateException =>
                "Couldn't reach Key Vault. Check the vault names and any firewall or network rules.",
            RequestFailedException e => $"Key Vault returned an error (status {e.Status}).",
            _ => null
        };

        if (summary is null || (exception is AggregateException aggregate && !IsTransportFailure(aggregate)))
        {
            message = "";
            return false;
        }

        message = summary + Environment.NewLine + "Details: " + FirstLine(Innermost(exception).Message);
        return true;
    }

    // Azure.Core throws an AggregateException when every retry failed without a response,
    // for example when the vault's host name doesn't resolve or the connection is refused.
    private static bool IsTransportFailure(AggregateException aggregate)
    {
        return aggregate.InnerExceptions.Count > 0 &&
               aggregate.InnerExceptions.All(e => e is RequestFailedException { Status: 0 });
    }

    private static Exception Innermost(Exception exception)
    {
        // Only transport-failure aggregates get this far, and they always hold at least one exception.
        return exception is AggregateException aggregate ? aggregate.InnerExceptions[0] : exception;
    }

    private static string FirstLine(string text)
    {
        var end = text.IndexOfAny(new[] { '\r', '\n' });
        return end < 0 ? text : text[..end];
    }
}
