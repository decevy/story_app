using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>A story in a list of stories, as one user sees it.</summary>
/// <param name="Id">The story's id.</param>
/// <param name="Title">The story's title; <see langword="null"/> while it has none.</param>
/// <param name="IsYourTurn">Whether the user may write the next passage.</param>
public sealed record StorySummary(StoryId Id, string? Title, bool IsYourTurn);
