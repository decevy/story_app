using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using StoryApp.Common.Api;
using StoryApp.Modules.Identity.Application;

namespace StoryApp.Modules.Identity.Api;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth");

        // For OpenAPI: the return type says an error answer can come, not which one. The 400 comes from validation, before the handler runs.
        auth.MapPost("/register", RegisterAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }

    // No Location header yet: there is no endpoint to fetch a user.
    private static async Task<Results<Created<RegisterResponse>, ProblemHttpResult>> RegisterAsync(
        RegisterRequest request, AccountService accounts, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(request.Email, request.PenName, request.Password, cancellationToken);
        if (result.IsError)
        {
            return result.Errors.ToProblem();
        }

        return TypedResults.Created((string?)null, new RegisterResponse(result.Value, PenNameRules.Clean(request.PenName)));
    }
}
