using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Wallet.Api.Errors;

namespace Wallet.Api.Documentation;

public sealed class ProblemDetailsSchemaTransformer : IOpenApiSchemaTransformer
{
    private static readonly string[] ExtensionNames = [WalletProblemDetails.CodeExtension, ApiServiceCollectionExtensions.TraceIdExtension];

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (type != typeof(ProblemDetails) && type != typeof(HttpValidationProblemDetails))
        {
            return Task.CompletedTask;
        }

        schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
        schema.Required ??= new HashSet<string>();
        foreach (var name in ExtensionNames)
        {
            schema.Properties[name] = new OpenApiSchema { Type = JsonSchemaType.String };
            schema.Required.Add(name);
        }

        return Task.CompletedTask;
    }
}
