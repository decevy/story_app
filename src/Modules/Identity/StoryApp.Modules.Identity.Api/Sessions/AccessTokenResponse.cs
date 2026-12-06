namespace StoryApp.Modules.Identity.Api.Sessions;

/// <summary>The answer of logging in and of refreshing; the refresh token travels only in its cookie.</summary>
/// <param name="AccessToken">The JWT to send as a bearer token. Keep it in memory only.</param>
/// <param name="ExpiresIn">
/// Seconds until the access token expires, counted from this response, so the client's clock does not matter.
/// </param>
public sealed record AccessTokenResponse(string AccessToken, int ExpiresIn);
