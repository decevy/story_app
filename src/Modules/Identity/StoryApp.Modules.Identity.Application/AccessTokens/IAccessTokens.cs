using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Application.AccessTokens;

/// <summary>
/// Hands out access tokens: short-lived, signed, and stored nowhere. Whoever checks one needs only the public key.
/// </summary>
public interface IAccessTokens
{
    AccessToken Issue(UserId userId);
}
