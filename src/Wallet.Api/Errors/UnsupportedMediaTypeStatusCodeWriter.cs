using Microsoft.AspNetCore.Diagnostics;

namespace Wallet.Api.Errors;

/// <summary>
/// The framework answers a body sent with a non-JSON Content-Type (for example text/plain) by setting
/// 415 without throwing, so the exception handler never sees it. This writer gives that empty 415 the
/// same ProblemDetails body. Every other status keeps the framework's empty body.
/// </summary>
public static class UnsupportedMediaTypeStatusCodeWriter
{
    public static async Task WriteAsync(StatusCodeContext context)
    {
        var httpContext = context.HttpContext;
        if (httpContext.Response.StatusCode != StatusCodes.Status415UnsupportedMediaType)
        {
            return;
        }

        var problemDetails = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = WalletProblemDetails.UnsupportedMediaType(),
        });
    }
}
