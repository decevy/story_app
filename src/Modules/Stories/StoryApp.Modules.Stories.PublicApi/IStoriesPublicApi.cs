namespace StoryApp.Modules.Stories.PublicApi;

/// <summary>What other modules may ask of the Stories module (ADR-0003).</summary>
public interface IStoriesPublicApi
{
    /// <summary>
    /// Story <paramref name="storyId"/> as the AI writer reads it: one running text, without its writers.
    /// </summary>
    /// <returns>The story; <see langword="null"/> when there is no such story.</returns>
    Task<StoryContext?> GetContextAsync(Guid storyId, CancellationToken cancellationToken);

    /// <summary>
    /// Writes <paramref name="passage"/> as story <paramref name="storyId"/>'s AI writer, as passage number
    /// <paramref name="passageNumber"/>, and announces it like any other passage.
    /// </summary>
    /// <remarks>
    /// Nothing happens when that number is already written, or it is not the AI writer's turn: a second job for the same
    /// turn never adds a second passage. The story's rules still hold, as for every writer.
    /// </remarks>
    Task WriteAsAiWriterAsync(Guid storyId, int passageNumber, AiPassage passage, CancellationToken cancellationToken);
}
