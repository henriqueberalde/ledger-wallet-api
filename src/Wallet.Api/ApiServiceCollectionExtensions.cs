using System.Diagnostics;
using System.Text.Json.Serialization;
using Wallet.Api.Errors;
using Wallet.Api.Json;

namespace Wallet.Api;

public static class ApiServiceCollectionExtensions
{
    public const string TraceIdExtension = "traceId";

    public static IServiceCollection AddWalletApi(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new MoneyJsonConverter());
            options.SerializerOptions.Converters.Add(new UtcTimestampJsonConverter());
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        });

        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions[TraceIdExtension] =
                    Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);

        services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

        return services;
    }
}
