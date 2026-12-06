using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>A session that was just saved, with its first refresh token.</summary>
public sealed record NewSession(SessionId Id, RefreshToken RefreshToken);
