namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// A member of one story, human or AI, who takes turns writing it.
/// A person who writes in three stories has three writers, all with the same <see cref="UserId"/>.
/// </summary>
public sealed class Writer
{
    private Writer(WriterId id, WriterKind kind, UserId? userId)
    {
        Id = id;
        Kind = kind;
        UserId = userId;
    }

    public WriterId Id { get; }

    /// <summary>The story this writer belongs to. Set by <see cref="Story.Create"/>.</summary>
    public StoryId StoryId { get; internal set; }

    public WriterKind Kind { get; }

    /// <summary>The Identity user behind a human writer; <c>null</c> for the AI.</summary>
    public UserId? UserId { get; }

    /// <summary>The writer's place in the story's turn order: 0 for the first. Set by <see cref="Story.Create"/>.</summary>
    public int Position { get; internal set; }

    public static Writer ForUser(UserId userId) => new(WriterId.New(), WriterKind.Human, userId);

    public static Writer ForAi() => new(WriterId.New(), WriterKind.Ai, null);
}
