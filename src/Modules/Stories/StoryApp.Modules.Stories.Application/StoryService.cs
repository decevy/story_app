using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>The use cases that change a story.</summary>
public sealed class StoryService(IStories stories)
{
    /// <summary>
    /// Starts a story with <paramref name="userId"/> and the AI writer as its writers, in that turn order,
    /// so the user who starts it writes the first passage.
    /// </summary>
    public async Task<Story> StartAsync(UserId userId, string? title, CancellationToken cancellationToken)
    {
        var story = Story.Create(title, [Writer.ForUser(userId), Writer.ForAi()]);
        await stories.AddAsync(story, cancellationToken);
        return story;
    }
}
