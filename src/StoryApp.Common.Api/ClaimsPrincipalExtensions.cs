using System.Security.Claims;

namespace StoryApp.Common.Api;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The id of the signed-in user: the access token's <c>sub</c> claim. <see langword="null"/> when it is missing,
    /// not a GUID or empty; a valid token always has one, so callers treat that like a user that no longer exists.
    /// Each module makes its own user id from it.
    /// </summary>
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var id) && id != Guid.Empty ? id : null;
}
