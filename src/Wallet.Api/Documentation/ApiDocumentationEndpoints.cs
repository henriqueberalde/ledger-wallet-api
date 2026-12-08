using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

namespace Wallet.Api.Documentation;

public static class ApiDocumentationEndpoints
{
    public const string DocumentName = "v1";
    public const string DocumentRoutePattern = "/openapi/{documentName}.json";
    public const string ScalarPath = "/scalar";

    public static IEndpointRouteBuilder MapApiDocumentation(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<ApiDocumentationOptions>>().Value;
        if (!options.Enabled)
        {
            return app;
        }

        app.MapOpenApi(DocumentRoutePattern);
        app.MapScalarApiReference(ScalarPath, scalar => scalar.WithOpenApiRoutePattern(DocumentRoutePattern));
        return app;
    }
}
