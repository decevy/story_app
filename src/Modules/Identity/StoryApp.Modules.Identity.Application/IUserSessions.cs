using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>The sessions store. It only ever sees the hash of a refresh token, never the token itself.</summary>
public interface IUserSessions
{
    /// <summary>Saves a new session.</summary>
    Task StartAsync(
        SessionId id, UserId userId, byte[] tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt,
        CancellationToken cancellationToken);
}
