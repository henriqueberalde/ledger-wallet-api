using Microsoft.Extensions.Logging;

namespace Wallet.Api.IntegrationTests.Support;

public sealed record CapturedLogEntry(
    LogLevel Level,
    string Category,
    string Message,
    IReadOnlyList<KeyValuePair<string, string?>> State,
    string? ExceptionText)
{
    /// <summary>True when the text appears in the message, any state value or the exception text.</summary>
    public bool ContainsText(string text) =>
        Message.Contains(text, StringComparison.Ordinal)
        || State.Any(pair => (pair.Value?.Contains(text, StringComparison.Ordinal) ?? false))
        || (ExceptionText?.Contains(text, StringComparison.Ordinal) ?? false);
}
