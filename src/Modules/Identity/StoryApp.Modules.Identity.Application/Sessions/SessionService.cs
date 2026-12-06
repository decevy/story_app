using ErrorOr;
using Microsoft.Extensions.Options;
using StoryApp.Modules.Identity.Application.AccessTokens;
using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>
/// Sessions: logging in, refreshing and logging out. Each session has one refresh token that is replaced on
/// every refresh; an old one coming back means it was copied, so the session ends (ADR-0012). The store makes the
/// tokens and keeps their hashes; the rules for when a token still works are here.
/// </summary>
public sealed class SessionService(
    IUserAccounts accounts,
    IUserSessions sessions,
    IAccessTokens accessTokens,
    TimeProvider time,
    IOptions<SessionOptions> options)
{
    /// <returns>
    /// The new session, or <see cref="IdentityErrors.InvalidCredentials"/> or <see cref="IdentityErrors.LockedOut"/>.
    /// </returns>
    public async Task<ErrorOr<SessionTokens>> LogInAsync(string email, string password, CancellationToken cancellationToken)
    {
        var userId = await accounts.CheckPasswordAsync(email, password, cancellationToken);
        if (userId.IsError)
        {
            return userId.Errors;
        }

        var now = time.GetUtcNow();
        var session = await sessions.StartAsync(
            userId.Value, now, now + options.Value.Lifetime, cancellationToken);

        return new SessionTokens(session.Id, userId.Value, session.RefreshToken, accessTokens.Issue(userId.Value));
    }

    /// <summary>
    /// Replaces the refresh token with a new one, moves the end of the session to <see cref="SessionOptions.Lifetime"/>
    /// from now, and issues a new access token. A token that was already replaced ends the session.
    /// </summary>
    /// <returns>The session's new tokens, or <see cref="IdentityErrors.InvalidRefreshToken"/>.</returns>
    public async Task<ErrorOr<SessionTokens>> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var session = await sessions.FindAsync(refreshToken, cancellationToken);
        if (session is null)
            return IdentityErrors.InvalidRefreshToken;

        var now = time.GetUtcNow();
        if (session.ExpiresAt <= now)
        {
            await sessions.DeleteAsync(session.Id, cancellationToken);
            return IdentityErrors.InvalidRefreshToken;
        }

        // The session exists but the token is not its current one: an old token, so a copy is in someone's hands.
        if (!session.IsCurrent)
        {
            await sessions.DeleteAsync(session.Id, cancellationToken);
            return IdentityErrors.InvalidRefreshToken;
        }

        var newRefreshToken = await sessions.RotateAsync(
            refreshToken, now + options.Value.Lifetime, cancellationToken);

        // Another request with the same token replaced it first: from here on, this token is an old one too.
        if (newRefreshToken is null)
        {
            await sessions.DeleteAsync(session.Id, cancellationToken);
            return IdentityErrors.InvalidRefreshToken;
        }

        return new SessionTokens(session.Id, session.UserId, newRefreshToken, accessTokens.Issue(session.UserId));
    }

    /// <summary>
    /// Ends the session the refresh token belongs to, also when the token is an earlier one or the session has
    /// expired. Anything that is no token of a session is ignored: afterwards there is no session either way.
    /// </summary>
    public async Task LogOutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var session = await sessions.FindAsync(refreshToken, cancellationToken);
        if (session is not null)
            await sessions.DeleteAsync(session.Id, cancellationToken);
    }
}
