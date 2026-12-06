namespace StoryApp.Modules.Identity.Application.AccessTokens;

/// <summary>A signed access token (a JWT) and the moment it stops being valid.</summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
