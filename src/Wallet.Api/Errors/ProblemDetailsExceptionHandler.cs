using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Wallet.Domain.Accounts;
using Wallet.Domain.Common;

namespace Wallet.Api.Errors;

public sealed class ProblemDetailsExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<ProblemDetailsExceptionHandler> logger) : IExceptionHandler
{
    private const string BodyKey = "body";
    private const string BodyMessage = "The request body must be a JSON object.";
    private const string InvalidTypeMessage = "The value has an invalid JSON type.";
    private const string PathRoot = "$.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException { StatusCode: not (StatusCodes.Status400BadRequest or StatusCodes.Status415UnsupportedMediaType) } other)
        {
            // Kestrel limits (413, 408, 431, ...): keep the framework's real status, no body.
            // The exception middleware resets the status to 500 before it calls handlers, so a handler
            // that declined would turn these into 500.
            httpContext.Response.StatusCode = other.StatusCode;
            return true;
        }

        var problem = exception switch
        {
            DomainValidationException validation => FromDomain(validation),
            AccountNotFoundException => WalletProblemDetails.AccountNotFound(),
            AccountAlreadyExistsException => WalletProblemDetails.AccountAlreadyExists(),
            BadHttpRequestException { StatusCode: StatusCodes.Status415UnsupportedMediaType } =>
                WalletProblemDetails.UnsupportedMediaType(),
            BadHttpRequestException badRequest => FromBadRequest(badRequest),
            _ => FromUnexpected(exception),
        };

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
        });
    }

    private static HttpValidationProblemDetails FromDomain(DomainValidationException exception)
    {
        var errors = exception.Failures
            .GroupBy(f => JsonNamingPolicy.CamelCase.ConvertName(f.Field))
            .ToDictionary(g => g.Key, g => g.Select(f => f.Message).ToArray());
        return WalletProblemDetails.Validation(errors);
    }

    private static HttpValidationProblemDetails FromBadRequest(BadHttpRequestException exception)
    {
        // A JsonException wrapping another JsonException is a syntax error (the reader's own exception
        // type is internal); any other JsonException is a type mismatch whose Path names the property.
        var property = exception.InnerException is JsonException { InnerException: not JsonException } json
            ? TopLevelProperty(json.Path)
            : null;
        var errors = property is null
            ? new Dictionary<string, string[]> { [BodyKey] = [BodyMessage] }
            : new Dictionary<string, string[]> { [JsonNamingPolicy.CamelCase.ConvertName(property)] = [InvalidTypeMessage] };
        return WalletProblemDetails.Validation(errors);
    }

    private static string? TopLevelProperty(string? path)
    {
        if (path is null || !path.StartsWith(PathRoot, StringComparison.Ordinal))
        {
            return null;
        }

        var name = path[PathRoot.Length..].Split('.', '[')[0];
        return name.Length == 0 ? null : name;
    }

    private ProblemDetails FromUnexpected(Exception exception)
    {
        logger.LogError(exception, "Unhandled exception while processing a request");
        return WalletProblemDetails.InternalError();
    }
}
