using StoryApp.Modules.Identity.Application.AccessTokens;
using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>A session with the tokens that belong to it right now, after logging in or refreshing.</summary>
public sealed record SessionTokens(SessionId Id, UserId UserId, RefreshToken RefreshToken, AccessToken AccessToken);
