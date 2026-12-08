using Microsoft.OpenApi;

namespace Wallet.Api.Documentation;

public static class ApiDocumentationServiceCollectionExtensions
{
    private const string Title = "Wallet API";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddOptions<ApiDocumentationOptions>()
            .BindConfiguration(ApiDocumentationOptions.SectionName)
            .ValidateOnStart();

        services.AddOpenApi(ApiDocumentationEndpoints.DocumentName, options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo { Title = Title, Version = ApiDocumentationEndpoints.DocumentName };
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer<MoneySchemaTransformer>();
            options.AddSchemaTransformer<TimestampSchemaTransformer>();
            options.AddSchemaTransformer<ProblemDetailsSchemaTransformer>();
            options.AddOperationTransformer<LocationHeaderOperationTransformer>();
            options.AddDocumentTransformer<HealthEndpointsDocumentTransformer>();
        });

        return services;
    }
}
