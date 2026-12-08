using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Wallet.Api.Documentation;

public sealed class TimestampSchemaTransformer : IOpenApiSchemaTransformer
{
    private const string DateTimeFormat = "date-time";

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type == typeof(DateTimeOffset))
        {
            schema.Type = JsonSchemaType.String | ((schema.Type ?? default) & JsonSchemaType.Null);
            schema.Format = DateTimeFormat;
        }

        return Task.CompletedTask;
    }
}
