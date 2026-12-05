using Microsoft.AspNetCore.Http;

namespace StoryApp.Modules.Identity.Api;

/// <summary>
/// The cookie that carries the refresh token (ADR-0012). Name and options live only here: a browser deletes a cookie
/// only when name and path match the ones it was set with.
/// </summary>
internal static class RefreshTokenCookie
{
    /// <summary>The <c>__Secure-</c> prefix makes the browser refuse the cookie without <c>Secure</c> and HTTPS.</summary>
    public const string Name = "__Secure-refresh_token";

    /// <summary>
    /// Sets the cookie until the session ends. Scripts cannot read it, other sites cannot send it along,
    /// and it only reaches the auth endpoints.
    /// </summary>
    public static void Set(HttpResponse response, string refreshToken, DateTimeOffset expiresAt) =>
        response.Cookies.Append(Name, refreshToken, new CookieOptions
        {
            Expires = expiresAt,
            Path = "/api/auth",
            Secure = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
        });
}
