using System.Buffers.Text;
using System.Security.Cryptography;
using ErrorOr;
using Microsoft.Extensions.Options;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>
/// Sessions: logging in (and later, refreshing and logging out). Each session has one refresh token,
/// <c>&lt;session id&gt;.&lt;secret&gt;</c>; only the SHA-256 hash of the secret is stored (ADR-0012).
/// </summary>
public sealed class SessionService(
    IUserAccounts accounts,
    IUserSessions sessions,
    IAccessTokens accessTokens,
    TimeProvider time,
    IOptions<SessionOptions> options)
{
    private const int SecretLength = 32;

    /// <returns>
    /// The new session, or <see cref="IdentityErrors.InvalidCredentials"/> or <see cref="IdentityErrors.LockedOut"/>.
    /// </returns>
    public async Task<ErrorOr<StartedSession>> LogInAsync(string email, string password, CancellationToken cancellationToken)
    {
        var userId = await accounts.CheckPasswordAsync(email, password, cancellationToken);
        if (userId.IsError)
        {
            return userId.Errors;
        }

        var id = SessionId.New();
        var secret = RandomNumberGenerator.GetBytes(SecretLength);
        var now = time.GetUtcNow();
        var expiresAt = now + options.Value.Lifetime;

        await sessions.StartAsync(id, userId.Value, SHA256.HashData(secret), now, expiresAt, cancellationToken);
        var refreshToken = $"{id.Value}.{Base64Url.EncodeToString(secret)}";

        return new StartedSession(id, userId.Value, refreshToken, expiresAt, accessTokens.Issue(userId.Value));
    }
}
