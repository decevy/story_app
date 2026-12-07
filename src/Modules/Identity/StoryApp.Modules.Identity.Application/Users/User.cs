namespace StoryApp.Modules.Identity.Application.Users;

/// <summary>A user as they may see themselves.</summary>
public sealed record User(UserId Id, string Email, string PenName);
