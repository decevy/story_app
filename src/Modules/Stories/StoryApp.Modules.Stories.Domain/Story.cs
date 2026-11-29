using StoryApp.Modules.Stories.Domain.Ids;

namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// A story written in turns. Its writers take turns in a fixed order, starting with the first.
/// The story is the only way to add a passage, so the turn order cannot be bypassed.
/// </summary>
public sealed class Story
{
    private readonly List<Passage> _passages = [];

    private Story(StoryId id, string title, IReadOnlyList<Writer> writers)
    {
        Id = id;
        Title = title;
        Writers = writers;
    }

    public StoryId Id { get; }

    public string Title { get; }

    /// <summary>The writers in turn order.</summary>
    public IReadOnlyList<Writer> Writers { get; }

    public IReadOnlyList<Passage> Passages => _passages;

    /// <summary>The writer whose turn it is: round-robin over <see cref="Writers"/>, one passage per turn.</summary>
    public Writer CurrentWriter => Writers[_passages.Count % Writers.Count];

    /// <summary>Starts a story. The order of <paramref name="writers"/> is the turn order.</summary>
    public static Story Create(string title, IEnumerable<Writer> writers)
    {
        // All of this is visible in the request, so the API checks it first and failing here is a bug.
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Writer[] writersCopy = [.. writers];
        if (writersCopy.Length == 0)
        {
            throw new ArgumentException("A story needs at least one writer.", nameof(writers));
        }

        if (writersCopy.Count(w => w.Kind == WriterKind.Ai) > 1)
        {
            throw new ArgumentException("A story can have at most one AI writer.", nameof(writers));
        }

        var userIds = writersCopy.Where(w => w.UserId is not null).Select(w => w.UserId).ToList();
        if (userIds.Count == 0)
        {
            throw new ArgumentException("A story needs at least one human writer.", nameof(writers));
        }

        if (userIds.Count != userIds.Distinct().Count())
        {
            throw new ArgumentException("A user can be a writer in a story only once.", nameof(writers));
        }

        return new Story(StoryId.New(), title, writersCopy);
    }
}
