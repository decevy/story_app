using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application.Sessions;

namespace StoryApp.Modules.Identity.Infrastructure.Sessions;

internal sealed class UserSessions(IdentityModuleDbContext db) : IUserSessions
{
    public async Task<NewSession> StartAsync(
        UserId userId, DateTimeOffset createdAt, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var token = RefreshTokenParts.New(SessionId.New());

        db.Sessions.Add(new Session
        {
            Id = token.SessionId.Value,
            UserId = userId.Value,
            RefreshTokenHash = token.SecretHash(),
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);

        return new NewSession(token.SessionId, new RefreshToken(token.Format(), expiresAt));
    }

    public async Task<FoundSession?> FindAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = RefreshTokenParts.Parse(refreshToken);
        if (token is null)
            return null;

        // A projection: read only, nothing tracked.
        var session = await db.Sessions
            .Where(session => session.Id == token.SessionId.Value)
            .Select(session => new { session.UserId, session.RefreshTokenHash, session.ExpiresAt })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
            return null;

        return new FoundSession(
            token.SessionId, UserId.From(session.UserId), session.ExpiresAt, token.Matches(session.RefreshTokenHash));
    }

    // One UPDATE with the current hash in the WHERE: of two requests with the same token, only one changes a row.
    public async Task<RefreshToken?> RotateAsync(
        string currentRefreshToken, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var current = RefreshTokenParts.Parse(currentRefreshToken);
        if (current is null)
            return null;

        var currentHash = current.SecretHash();
        var next = RefreshTokenParts.New(current.SessionId);
        var nextHash = next.SecretHash();

        var updated = await db.Sessions
            .Where(session => session.Id == current.SessionId.Value && session.RefreshTokenHash == currentHash)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(session => session.RefreshTokenHash, nextHash)
                    .SetProperty(session => session.ExpiresAt, expiresAt),
                cancellationToken);

        return updated == 1 ? new RefreshToken(next.Format(), expiresAt) : null;
    }

    public Task DeleteAsync(SessionId id, CancellationToken cancellationToken)
        => db.Sessions.Where(session => session.Id == id.Value).ExecuteDeleteAsync(cancellationToken);
}
