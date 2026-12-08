using System.Net.Mime;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Wallet.Api.Health;

namespace Wallet.Api.Documentation;

public sealed class HealthEndpointsDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string HealthTag = "Health";
    private const string OkStatusCode = "200";
    private const string UnavailableStatusCode = "503";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Paths ??= [];
        document.Paths[HealthCheckEndpoints.LivenessPath] = ProbePath("The process is running.");
        document.Paths[HealthCheckEndpoints.ReadinessPath] = ProbePath(
            "The service and its database are ready.",
            (UnavailableStatusCode, "The database is not reachable."));
        return Task.CompletedTask;
    }

    private static OpenApiPathItem ProbePath(string okDescription, params (string Status, string Description)[] failures)
    {
        var operation = new OpenApiOperation
        {
            Tags = new HashSet<OpenApiTagReference> { new(HealthTag) },
            Responses = new OpenApiResponses { [OkStatusCode] = PlainText(okDescription) },
        };
        foreach (var (status, description) in failures)
        {
            operation.Responses[status] = PlainText(description);
        }

        return new OpenApiPathItem
        {
            Operations = new Dictionary<HttpMethod, OpenApiOperation> { [HttpMethod.Get] = operation },
        };
    }

    private static OpenApiResponse PlainText(string description) => new()
    {
        Description = description,
        Content = new Dictionary<string, OpenApiMediaType>
        {
            [MediaTypeNames.Text.Plain] = new() { Schema = new OpenApiSchema { Type = JsonSchemaType.String } },
        },
    };
}
