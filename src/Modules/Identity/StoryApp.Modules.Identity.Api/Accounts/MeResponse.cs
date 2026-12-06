using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Api.Accounts;

/// <summary>The logged-in user's own account.</summary>
public sealed record MeResponse(UserId Id, string Email, string PenName);
