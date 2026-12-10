using ErrorOr;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>
/// The repository of <see cref="Story"/>: each method that changes a story saves it right away.
/// </summary>
public interface IStories
{
    /// <summary>Saves a story that was just started, with its writers in turn order.</summary>
    Task AddAsync(Story story, CancellationToken cancellationToken);

    /// <summary>
    /// The story with its writers in turn order, or <c>null</c> if there is no story with this id.
    /// Its passages are not loaded: the story keeps what its rules need to know about them.
    /// </summary>
    Task<Story?> FindAsync(StoryId id, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a passage that <paramref name="story"/> just wrote, together with the story's new passage count and last
    /// seam, in one transaction. <paramref name="story"/> must have been loaded by <see cref="FindAsync"/> on this
    /// repository.
    /// </summary>
    /// <returns>
    /// <see cref="StoriesErrors.PassageAlreadyWritten"/> when another passage with the same number was saved first;
    /// then nothing is saved, and <paramref name="story"/> must be loaded again before it is written to.
    /// </returns>
    Task<ErrorOr<Success>> AddPassageAsync(Story story, Passage passage, CancellationToken cancellationToken);
}
