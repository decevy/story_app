using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using StoryApp.Common.Api;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Api;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth");

        // For OpenAPI: the return type says an error answer can come, not which one. The 400 comes from validation, before the handler runs.
        auth.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        auth.MapPost("/login", LogInAsync)
            .AllowAnonymous()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // Protected by the host's default policy: without a valid token the answer is a 401 before this runs.
        auth.MapGet("/me", GetMeAsync)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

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

    // The access token goes in the body, the refresh token only in its cookie.
    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> LogInAsync(
        LoginRequest request, SessionService sessions, HttpResponse response, TimeProvider time, CancellationToken cancellationToken)
    {
        var result = await sessions.LogInAsync(request.Email, request.Password, cancellationToken);
        if (result.IsError)
        {
            return result.Errors.ToProblem();
        }

        var started = result.Value;
        RefreshTokenCookie.Set(response, started.RefreshToken, started.ExpiresAt);

        var expiresIn = (int)(started.AccessToken.ExpiresAt - time.GetUtcNow()).TotalSeconds;
        return TypedResults.Ok(new LoginResponse(started.AccessToken.Value, expiresIn));
    }

    private static async Task<Results<Ok<MeResponse>, ProblemHttpResult>> GetMeAsync(
        ClaimsPrincipal user, AccountService accounts, CancellationToken cancellationToken)
    {
        // A valid token always has a "sub"; anything else is treated like an account that no longer exists.
        if (!Guid.TryParse(user.FindFirstValue("sub"), out var id) || id == Guid.Empty)
        {
            return new[] { IdentityErrors.UnknownUser }.ToProblem();
        }

        var result = await accounts.GetAsync(UserId.From(id), cancellationToken);
        if (result.IsError)
        {
            return result.Errors.ToProblem();
        }

        return TypedResults.Ok(new MeResponse(result.Value.Id, result.Value.Email, result.Value.PenName));
    }
}
