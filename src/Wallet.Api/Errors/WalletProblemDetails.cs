using Microsoft.AspNetCore.Mvc;

namespace Wallet.Api.Errors;

public static class WalletProblemDetails
{
    public const string CodeExtension = "code";

    private const string BadRequestType = "https://tools.ietf.org/html/rfc9110#section-15.5.1";
    private const string NotFoundType = "https://tools.ietf.org/html/rfc9110#section-15.5.5";
    private const string ConflictType = "https://tools.ietf.org/html/rfc9110#section-15.5.10";
    private const string UnsupportedMediaTypeType = "https://tools.ietf.org/html/rfc9110#section-15.5.16";
    private const string InternalServerErrorType = "https://tools.ietf.org/html/rfc9110#section-15.6.1";

    public static HttpValidationProblemDetails Validation(IDictionary<string, string[]> errors)
    {
        var problem = new HttpValidationProblemDetails(errors)
        {
            Type = BadRequestType,
            Title = "One or more validation errors occurred.",
            Status = StatusCodes.Status400BadRequest,
        };
        problem.Extensions[CodeExtension] = ErrorCodes.ValidationError;
        return problem;
    }

    public static ProblemDetails AccountNotFound() => Create(
        StatusCodes.Status404NotFound,
        NotFoundType,
        "Account not found.",
        "No account exists with the given identifier.",
        ErrorCodes.AccountNotFound);

    public static ProblemDetails AccountAlreadyExists() => Create(
        StatusCodes.Status409Conflict,
        ConflictType,
        "Account already exists.",
        "An account already exists for this owner document.",
        ErrorCodes.AccountAlreadyExists);

    public static ProblemDetails UnsupportedMediaType() => Create(
        StatusCodes.Status415UnsupportedMediaType,
        UnsupportedMediaTypeType,
        "Unsupported media type.",
        "The request body must be sent as application/json.",
        ErrorCodes.UnsupportedMediaType);

    public static ProblemDetails InternalError() => Create(
        StatusCodes.Status500InternalServerError,
        InternalServerErrorType,
        "An unexpected error occurred.",
        null,
        ErrorCodes.InternalError);

    private static ProblemDetails Create(int status, string type, string title, string? detail, string code)
    {
        var problem = new ProblemDetails { Type = type, Title = title, Status = status, Detail = detail };
        problem.Extensions[CodeExtension] = code;
        return problem;
    }
}
