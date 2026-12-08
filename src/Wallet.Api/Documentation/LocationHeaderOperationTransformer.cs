using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Wallet.Api.Documentation;

public sealed class LocationHeaderOperationTransformer : IOpenApiOperationTransformer
{
    private const string CreatedStatusCode = "201";
    private const string LocationHeader = "Location";
    private const string UriReferenceFormat = "uri-reference";

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (operation.Responses is not null
            && operation.Responses.TryGetValue(CreatedStatusCode, out var response)
            && response is OpenApiResponse created)
        {
            created.Headers ??= new Dictionary<string, IOpenApiHeader>();
            created.Headers[LocationHeader] = new OpenApiHeader
            {
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = UriReferenceFormat },
            };
        }

        return Task.CompletedTask;
    }
}
