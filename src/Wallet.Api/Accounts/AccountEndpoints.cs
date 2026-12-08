using Microsoft.AspNetCore.Http.HttpResults;
using Wallet.Api.Errors;
using Wallet.Application.Accounts;

namespace Wallet.Api.Accounts;

public static class AccountEndpoints
{
    public const string RoutePrefix = "/api/v1/accounts";

    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(RoutePrefix).WithTags("Accounts");

        group.MapPost(string.Empty, CreateAsync).WithName("CreateAccount")
            .Produces<AccountResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
        group.MapGet("/{id}", GetAsync).WithName("GetAccount")
            .Produces<AccountResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return endpoints;
    }

    private static async Task<Created<AccountResponse>> CreateAsync(
        CreateAccountRequest request,
        CreateAccountHandler handler,
        CancellationToken cancellationToken)
    {
        var details = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        return TypedResults.Created($"{RoutePrefix}/{details.Id}", AccountResponse.From(details));
    }

    private static async Task<Results<Ok<AccountResponse>, ProblemHttpResult>> GetAsync(
        string id,
        GetAccountHandler handler,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var accountId))
        {
            return TypedResults.Problem(WalletProblemDetails.AccountNotFound());
        }

        var details = await handler.HandleAsync(accountId, cancellationToken);
        return TypedResults.Ok(AccountResponse.From(details));
    }
}
