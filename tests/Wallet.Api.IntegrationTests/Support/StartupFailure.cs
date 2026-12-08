namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// Helpers for tests that expect the application to refuse to start. With minimal hosting,
/// WebApplicationFactory runs Program on another thread: when start-up validation fails, Program exits and
/// disposes the host's service provider while DeferredHost.StartAsync is still resolving a service from it.
/// The failure then surfaces either as the original exception or as an ObjectDisposedException, depending on timing.
/// </summary>
public static class StartupFailure
{
    // ObjectName reported by the ObjectDisposedException that a disposed DI container throws
    // (verified empirically: ServiceCollection().BuildServiceProvider(), Dispose(), GetService(...)).
    public const string DisposedContainerObjectName = "IServiceProvider";

    public static bool IsDisposedContainer(Exception? exception) =>
        exception is ObjectDisposedException { ObjectName: DisposedContainerObjectName };

    /// <summary>True when the exception or any inner exception names the configuration key.</summary>
    public static bool MentionsKey(Exception exception, string key)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current.Message.Contains(key, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
