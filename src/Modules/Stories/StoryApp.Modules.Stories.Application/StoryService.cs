using ErrorOr;
using Microsoft.Extensions.Logging;
using StoryApp.Common.Application;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.IntegrationEvents;

namespace StoryApp.Modules.Stories.Application;

/// <summary>The use cases that change a story.</summary>
public sealed class StoryService(IStories stories, IEventBus eventBus, ILogger<StoryService> logger)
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
    /// Writes the next passage of story <paramref name="storyId"/> as <paramref name="userId"/>'s writer, saves it, and
    /// publishes <see cref="PassageWritten"/> with the writer whose turn it is now.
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

        return await WriteAndAnnounceAsync(story, writer, seamBefore, segments, cancellationToken);
    }

    /// <summary>
    /// Writes passage number <paramref name="passageNumber"/> of story <paramref name="storyId"/> as its AI writer, saves
    /// it, and publishes <see cref="PassageWritten"/>, like <see cref="WritePassageAsync"/>. Nothing is written when there
    /// is no such story, that number is already written, or it is not the AI writer's turn.
    /// </summary>
    /// <remarks>
    /// Unlike a person, the AI writer writes in answer to an event, which can come twice or late. The number keeps a late
    /// job from writing text meant for an older story; a person's turn order already does that for them.
    /// </remarks>
    public async Task WriteAsAiWriterAsync(
        StoryId storyId, int passageNumber, Seam? seamBefore, IReadOnlyList<Segment> segments, CancellationToken cancellationToken)
    {
        var story = await stories.FindAsync(storyId, cancellationToken);
        if (story is null)
        {
            logger.LogInformation("AI passage {Number} of story {StoryId} skipped: no such story.", passageNumber, storyId);
            return;
        }

        if (story.PassageCount + 1 != passageNumber)
        {
            logger.LogInformation("AI passage {Number} of story {StoryId} skipped: already written.", passageNumber, storyId);
            return;
        }

        if (story.CurrentWriter.Kind != Domain.WriterKind.Ai)
        {
            logger.LogInformation("AI passage {Number} of story {StoryId} skipped: not the AI's turn.", passageNumber, storyId);
            return;
        }

        var written = await WriteAndAnnounceAsync(story, story.CurrentWriter, seamBefore, segments, cancellationToken);
        if (written.IsError && written.FirstError.Code == StoriesCodes.PassageAlreadyWritten)
        {
            logger.LogInformation("AI passage {Number} of story {StoryId} skipped: already written.", passageNumber, storyId);
            return;
        }

        if (written.IsError)
        {
            throw new InvalidOperationException($"The AI writer's passage could not be saved: {written.FirstError.Description}");
        }
    }

    private async Task<ErrorOr<Passage>> WriteAndAnnounceAsync(
        Story story, Writer writer, Seam? seamBefore, IReadOnlyList<Segment> segments, CancellationToken cancellationToken)
    {
        var passage = story.WritePassage(writer.Id, seamBefore, segments);
        var saved = await stories.AddPassageAsync(story, passage, cancellationToken);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        // The passage is saved, so it is announced even if the writer has gone away in the meantime.
        var next = story.CurrentWriter;
        await eventBus.PublishAsync(
            new PassageWritten(story.Id.Value, passage.Number, next.Id.Value, ContractMapper.ToEvent(next.Kind)), CancellationToken.None);

        return passage;
    }
}
