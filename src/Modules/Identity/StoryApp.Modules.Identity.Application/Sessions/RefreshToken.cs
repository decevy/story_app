namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>
/// A refresh token and the moment it stops working, which is also when its session ends. Only the store knows what
/// the value looks like and keeps just a hash of it, so the plain value exists only right after it is made.
/// </summary>
public sealed record RefreshToken(string Value, DateTimeOffset ExpiresAt);
