using StoryApp.Modules.Identity.Application.Users;

namespace StoryApp.Modules.Identity.Api.Users;

/// <param name="Id">The new user's id.</param>
/// <param name="PenName">The pen name as it was stored, after cleaning up.</param>
public sealed record RegisterResponse(UserId Id, string PenName);
