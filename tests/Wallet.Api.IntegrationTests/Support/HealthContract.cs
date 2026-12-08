namespace Wallet.Api.IntegrationTests.Support;

/// <summary>
/// The documented contract, spelled out literally on purpose: tests must not reference the production
/// constants, so that renaming a route, body or configuration key in src breaks them.
/// </summary>
public static class HealthContract
{
    public const string LivenessPath = "/health/live";
    public const string ReadinessPath = "/health/ready";
    public const string HealthyBody = "Healthy";
    public const string UnhealthyBody = "Unhealthy";
    public const string PlainTextMediaType = "text/plain";
    public const string ConnectionStringKey = "ConnectionStrings:Wallet";
}
