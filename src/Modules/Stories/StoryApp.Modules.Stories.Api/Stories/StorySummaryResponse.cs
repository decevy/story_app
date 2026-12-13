using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Api.Stories;

/// <summary>A story in the list of stories the user writes in, without its writers and passages.</summary>
/// <param name="Id">The story's id.</param>
/// <param name="Title">The story's title; <see langword="null"/> while it has none.</param>
/// <param name="IsYourTurn">Whether the user asking may write the next passage.</param>
public sealed record StorySummaryResponse(StoryId Id, string? Title, bool IsYourTurn)
{
    public static StorySummaryResponse From(StorySummary story) => new(story.Id, story.Title, story.IsYourTurn);
}
