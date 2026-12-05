using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>
/// A session that was just started. <see cref="RefreshToken"/> is <c>&lt;session id&gt;.&lt;secret&gt;</c> in plain
/// text, and this is the only moment it exists: only the hash of the secret is stored.
/// </summary>
public sealed record StartedSession(SessionId Id, UserId UserId, string RefreshToken, DateTimeOffset ExpiresAt);
