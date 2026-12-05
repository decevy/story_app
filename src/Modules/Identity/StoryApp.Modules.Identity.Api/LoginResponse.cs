namespace StoryApp.Modules.Identity.Api;

/// <param name="AccessToken">The JWT to send as a bearer token. Keep it in memory only.</param>
/// <param name="ExpiresIn">
/// Seconds until the access token expires, counted from this response, so the client's clock does not matter.
/// </param>
public sealed record LoginResponse(string AccessToken, int ExpiresIn);
