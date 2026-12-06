using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>
/// The sessions store. It makes the refresh tokens and keeps only a hash of each, the way passwords are kept;
/// the rules for when a token still works are <see cref="SessionService"/>'s.
/// </summary>
public interface IUserSessions
{
    /// <summary>Saves a new session and returns its first refresh token.</summary>
    Task<NewSession> StartAsync(
        UserId userId, DateTimeOffset createdAt, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    /// <summary>
    /// The session the refresh token belongs to, or <c>null</c> if it is no refresh token or the session no
    /// longer exists.
    /// </summary>
    Task<FoundSession?> FindAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the refresh token with a new one and moves the end of the session, but only if
    /// <paramref name="currentRefreshToken"/> is still the session's current one. Returns <c>null</c> if another
    /// request replaced it first. It does not check whether the session has ended: that is the caller's job.
    /// </summary>
    Task<RefreshToken?> RotateAsync(
        string currentRefreshToken, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    /// <summary>Ends the session. Nothing happens if it no longer exists.</summary>
    Task DeleteAsync(SessionId id, CancellationToken cancellationToken);
}
