using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.Stories.Api.Stories;

/// <param name="Title">The story's title, if the user wants one yet; it is optional so writing can start right away.</param>
public sealed record StartStoryRequest([property: MaxLength(200)] string? Title);
