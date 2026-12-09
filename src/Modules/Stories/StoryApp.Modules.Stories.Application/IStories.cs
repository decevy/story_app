using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>
/// The repository of <see cref="Story"/>: each method that changes a story saves it right away.
/// </summary>
public interface IStories
{
    /// <summary>Saves a story that was just started, with its writers in turn order.</summary>
    Task AddAsync(Story story, CancellationToken cancellationToken);

    /// <summary>The story with its writers in turn order, or <c>null</c> if there is no story with this id.</summary>
    Task<Story?> FindAsync(StoryId id, CancellationToken cancellationToken);
}
