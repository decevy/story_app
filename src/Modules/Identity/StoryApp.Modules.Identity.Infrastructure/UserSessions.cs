using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Infrastructure;

internal sealed class UserSessions(IdentityModuleDbContext db) : IUserSessions
{
    public async Task StartAsync(
        SessionId id, UserId userId, byte[] tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        db.Sessions.Add(new Session
        {
            Id = id.Value,
            UserId = userId.Value,
            TokenHash = tokenHash,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
