using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application.Accounts;

/// <summary>An account as its owner may see it.</summary>
public sealed record Account(UserId Id, string Email, string PenName);
