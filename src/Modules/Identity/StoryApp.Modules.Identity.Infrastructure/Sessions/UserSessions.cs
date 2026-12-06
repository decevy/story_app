using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Identity.Application.Ids;
using StoryApp.Modules.Identity.Application.Sessions;

namespace StoryApp.Modules.Identity.Infrastructure.Sessions;

internal sealed class UserSessions(IdentityModuleDbContext db) : IUserSessions
{
    public async Task<NewSession> StartAsync(
        UserId userId, DateTimeOffset createdAt, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var id = SessionId.New();
        var (token, secretHash) = RefreshTokenFormat.Create(id);

        db.Sessions.Add(new Session
        {
            Id = id.Value,
            UserId = userId.Value,
            RefreshTokenHash = secretHash,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);

        return new NewSession(id, new RefreshToken(token, expiresAt));
    }

    public async Task<FoundSession?> FindAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var parsed = RefreshTokenFormat.Parse(refreshToken);
        if (parsed is null)
            return null;

        var (id, secret) = parsed.Value;

        // A projection: read only, nothing tracked.
        var session = await db.Sessions
            .Where(session => session.Id == id.Value)
            .Select(session => new { session.UserId, session.RefreshTokenHash, session.ExpiresAt })
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null)
            return null;

        return new FoundSession(
            id, UserId.From(session.UserId), session.ExpiresAt, RefreshTokenFormat.Matches(secret, session.RefreshTokenHash));
    }

    // One UPDATE with the current hash in the WHERE: of two requests with the same token, only one changes a row.
    public async Task<RefreshToken?> RotateAsync(
        string currentRefreshToken, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var parsed = RefreshTokenFormat.Parse(currentRefreshToken);
        if (parsed is null)
            return null;

        var (id, secret) = parsed.Value;
        var currentHash = RefreshTokenFormat.Hash(secret);
        var (newToken, newHash) = RefreshTokenFormat.Create(id);

        var updated = await db.Sessions
            .Where(session => session.Id == id.Value && session.RefreshTokenHash == currentHash)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(session => session.RefreshTokenHash, newHash)
                    .SetProperty(session => session.ExpiresAt, expiresAt),
                cancellationToken);

        return updated == 1 ? new RefreshToken(newToken, expiresAt) : null;
    }

    public Task DeleteAsync(SessionId id, CancellationToken cancellationToken)
        => db.Sessions.Where(session => session.Id == id.Value).ExecuteDeleteAsync(cancellationToken);
}
