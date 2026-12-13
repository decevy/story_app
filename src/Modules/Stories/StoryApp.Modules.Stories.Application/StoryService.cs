using ErrorOr;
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

    /// <summary>
    /// Writes the next passage of story <paramref name="storyId"/> as <paramref name="userId"/>'s writer, and saves it.
    /// </summary>
    /// <returns>
    /// The saved passage; <see cref="StoriesErrors.StoryNotFound"/> when the user does not write in such a story,
    /// <see cref="StoriesErrors.NotYourTurn"/> when it is another writer's turn, or
    /// <see cref="StoriesErrors.PassageAlreadyWritten"/> when another passage was saved at this place first.
    /// </returns>
    public async Task<ErrorOr<Passage>> WritePassageAsync(
        UserId userId, StoryId storyId, Seam? seamBefore, IReadOnlyList<Segment> segments, CancellationToken cancellationToken)
    {
        var story = await stories.FindAsync(storyId, cancellationToken);
        var writer = story?.Writers.SingleOrDefault(w => w.UserId == userId);
        if (story is null || writer is null)
        {
            return StoriesErrors.StoryNotFound;
        }

        if (story.CurrentWriter.Id != writer.Id)
        {
            return StoriesErrors.NotYourTurn;
        }

        var passage = story.WritePassage(writer.Id, seamBefore, segments);
        var saved = await stories.AddPassageAsync(story, passage, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        return passage;
    }
}
