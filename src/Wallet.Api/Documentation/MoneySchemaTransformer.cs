using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Wallet.Api.Documentation;

public sealed class MoneySchemaTransformer : IOpenApiSchemaTransformer
{
    private const string DecimalFormat = "decimal";

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type == typeof(decimal))
        {
            schema.Type = JsonSchemaType.Number | ((schema.Type ?? default) & JsonSchemaType.Null);
            schema.Format = DecimalFormat;
            schema.Pattern = null;
        }

        return Task.CompletedTask;
    }
}
