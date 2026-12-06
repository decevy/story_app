using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>
/// The session a refresh token points to. <see cref="IsCurrent"/> is <c>false</c> when the session exists but the
/// token is an earlier one it has since replaced.
/// </summary>
public sealed record FoundSession(SessionId Id, UserId UserId, DateTimeOffset ExpiresAt, bool IsCurrent);
