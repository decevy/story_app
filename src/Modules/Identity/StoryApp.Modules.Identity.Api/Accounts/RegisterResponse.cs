using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Api.Accounts;

/// <param name="Id">The new user's id.</param>
/// <param name="PenName">The pen name as it was stored, after cleaning up.</param>
public sealed record RegisterResponse(UserId Id, string PenName);
