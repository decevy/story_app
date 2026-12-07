using StoryApp.Modules.Identity.Application.Users;

namespace StoryApp.Modules.Identity.Api.Users;

/// <summary>The logged-in user, as they may see themselves.</summary>
public sealed record MeResponse(UserId Id, string Email, string PenName);
