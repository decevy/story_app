namespace StoryApp.Modules.Stories.IntegrationEvents;

/// <summary>
/// A passage was saved in story <paramref name="StoryId"/>, and it is now <paramref name="NextWriterId"/>'s turn.
/// </summary>
/// <param name="StoryId">The story the passage was written in.</param>
/// <param name="PassageNumber">The passage's place in the story: 1, 2, 3…</param>
/// <param name="NextWriterId">The writer whose turn it is now.</param>
/// <param name="NextWriterKind">Whether that writer is a person or the AI writer.</param>
public sealed record PassageWritten(Guid StoryId, int PassageNumber, Guid NextWriterId, WriterKind NextWriterKind);
