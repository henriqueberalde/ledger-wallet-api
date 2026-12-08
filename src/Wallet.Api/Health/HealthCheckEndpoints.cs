using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Wallet.Api.Health;

public static class HealthCheckEndpoints
{
    public const string LivenessPath = "/health/live";
    public const string ReadinessPath = "/health/ready";

    public static IEndpointRouteBuilder MapHealthCheckEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks(LivenessPath, new HealthCheckOptions
        {
            Predicate = _ => false,
        });

        return endpoints;
    }
}
