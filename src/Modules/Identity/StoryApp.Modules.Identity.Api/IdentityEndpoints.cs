using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using StoryApp.Common.Api;
using StoryApp.Modules.Identity.Api.Accounts;
using StoryApp.Modules.Identity.Api.Sessions;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application.Ids;
using StoryApp.Modules.Identity.Application.Sessions;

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

        // Open: the access token has usually just expired when this is called. The cookie is the credential.
        auth.MapPost("/refresh", RefreshAsync)
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // Open for the same reason as refresh. Always 204: afterwards there is no session, whatever came in.
        auth.MapPost("/logout", LogOutAsync)
            .AllowAnonymous();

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

    private static async Task<Results<Ok<AccessTokenResponse>, ProblemHttpResult>> LogInAsync(
        LoginRequest request, SessionService sessions, HttpResponse response, TimeProvider time, CancellationToken cancellationToken)
    {
        var result = await sessions.LogInAsync(request.Email, request.Password, cancellationToken);
        if (result.IsError)
        {
            return result.Errors.ToProblem();
        }

        return TypedResults.Ok(Answer(result.Value, response, time));
    }

    private static async Task<Results<Ok<AccessTokenResponse>, ProblemHttpResult>> RefreshAsync(
        HttpRequest request, HttpResponse response, SessionService sessions, TimeProvider time, CancellationToken cancellationToken)
    {
        var refreshToken = RefreshTokenCookie.Read(request);
        var result = refreshToken is null
            ? IdentityErrors.InvalidRefreshToken
            : await sessions.RefreshAsync(refreshToken, cancellationToken);

        if (result.IsError)
        {
            // Whatever went wrong, the cookie is of no use any more.
            RefreshTokenCookie.Delete(response);
            return result.Errors.ToProblem();
        }

        return TypedResults.Ok(Answer(result.Value, response, time));
    }

    private static async Task<NoContent> LogOutAsync(
        HttpRequest request, HttpResponse response, SessionService sessions, CancellationToken cancellationToken)
    {
        var refreshToken = RefreshTokenCookie.Read(request);
        if (refreshToken is not null)
            await sessions.LogOutAsync(refreshToken, cancellationToken);

        RefreshTokenCookie.Delete(response);
        return TypedResults.NoContent();
    }

    // The access token goes in the body, the refresh token only in its cookie.
    private static AccessTokenResponse Answer(SessionTokens tokens, HttpResponse response, TimeProvider time)
    {
        RefreshTokenCookie.Set(response, tokens.RefreshToken);

        var expiresIn = (int)(tokens.AccessToken.ExpiresAt - time.GetUtcNow()).TotalSeconds;
        return new AccessTokenResponse(tokens.AccessToken.Value, expiresIn);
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
