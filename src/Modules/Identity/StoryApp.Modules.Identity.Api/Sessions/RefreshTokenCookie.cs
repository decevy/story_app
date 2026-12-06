using Microsoft.AspNetCore.Http;
using StoryApp.Modules.Identity.Application.Sessions;

namespace StoryApp.Modules.Identity.Api.Sessions;

/// <summary>
/// The cookie that carries the refresh token (ADR-0012). Name and options live only here: a browser deletes a cookie
/// only when name and path match the ones it was set with.
/// </summary>
internal static class RefreshTokenCookie
{
    /// <summary>The <c>__Secure-</c> prefix makes the browser refuse the cookie without <c>Secure</c> and HTTPS.</summary>
    public const string Name = "__Secure-refresh_token";

    /// <summary>
    /// Sets the cookie until the token stops working. Scripts cannot read it, other sites cannot send it along,
    /// and it only reaches the auth endpoints.
    /// </summary>
    public static void Set(HttpResponse response, RefreshToken refreshToken) =>
        response.Cookies.Append(Name, refreshToken.Value, Options(refreshToken.ExpiresAt));

    /// <summary>The refresh token the browser sent, or <c>null</c>.</summary>
    public static string? Read(HttpRequest request) => request.Cookies[Name];

    /// <summary>Tells the browser to forget the cookie; it must match the name and path it was set with.</summary>
    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options(expiresAt: null));

    private static CookieOptions Options(DateTimeOffset? expiresAt) => new()
    {
        Expires = expiresAt,
        Path = "/api/auth",
        Secure = true,
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
    };
}
