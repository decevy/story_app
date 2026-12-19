using ErrorOr;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>The Stories module's reads: what screens show, shaped for one use each and never tracked.</summary>
public interface IStoriesQueries
{
    /// <summary>The stories <paramref name="userId"/> writes in.</summary>
    Task<IReadOnlyList<StorySummary>> ListForUserAsync(UserId userId, CancellationToken cancellationToken);

    /// <summary>Story <paramref name="storyId"/> with its writers and passages, as <paramref name="userId"/> sees it.</summary>
    /// <returns>The story; <see cref="StoriesErrors.StoryNotFound"/> when the user does not write in such a story.</returns>
    Task<ErrorOr<StoryDetail>> GetForUserAsync(UserId userId, StoryId storyId, CancellationToken cancellationToken);

    /// <summary>The text of story <paramref name="storyId"/>; <see langword="null"/> when there is no such story.</summary>
    Task<StoryText?> GetTextAsync(StoryId storyId, CancellationToken cancellationToken);
}
