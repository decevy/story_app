using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using StoryApp.Modules.Identity.Application;

namespace StoryApp.Modules.Identity.Api;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth");

        // The error answers don't come from the handler: 400 from validation, 409 from the host's exception handler.
        auth.MapPost("/register", RegisterAsync)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }

    // No Location header yet: there is no endpoint to fetch a user.
    private static async Task<Created<RegisterResponse>> RegisterAsync(
        RegisterRequest request, AccountService accounts, CancellationToken cancellationToken)
    {
        var id = await accounts.RegisterAsync(request.Email, request.PenName, request.Password, cancellationToken);

        return TypedResults.Created((string?)null, new RegisterResponse(id, PenNameRules.Clean(request.PenName)));
    }
}
