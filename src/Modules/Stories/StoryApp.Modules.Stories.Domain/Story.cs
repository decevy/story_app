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
    /// <exception cref="DomainException">No human writer, more than one AI writer, or a user twice.</exception>
    public static Story Create(string title, IEnumerable<Writer> writers)
    {
        // The API checks the shape of the input, so an empty title here is a bug.
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Writer[] writersCopy = [.. writers];
        DomainException.ThrowIf(writersCopy.Count(w => w.Kind == WriterKind.Ai) > 1, "A story can have at most one AI writer.");

        var userIds = writersCopy.Where(w => w.UserId is not null).Select(w => w.UserId).ToList();
        DomainException.ThrowIf(userIds.Count == 0, "A story needs at least one human writer.");
        DomainException.ThrowIf(userIds.Count != userIds.Distinct().Count(), "A user can be a writer in a story only once.");

        return new Story(StoryId.New(), title, writersCopy);
    }

    /// <summary>
    /// Adds the next passage, written by <paramref name="writerId"/>. The turn then moves to the next writer.
    /// </summary>
    /// <remarks>
    /// <paramref name="seamBefore"/> is how this passage joins the one before. <see langword="null"/> takes over the seam
    /// after the last segment of the previous passage; a value overrides it. The first passage always starts with
    /// <see cref="Seam.Chapter"/>, whatever is passed.
    /// </remarks>
    /// <exception cref="DomainException">The writer is not a member, or it is not their turn.</exception>
    public Passage AddPassage(WriterId writerId, Seam? seamBefore, IEnumerable<Segment> segments)
    {
        DomainException.ThrowIf(!Writers.Any(w => w.Id == writerId), "This writer is not a member of the story.");
        DomainException.ThrowIf(CurrentWriter.Id != writerId, "It is not this writer's turn.");

        var seam = _passages.Count == 0
            ? Seam.Chapter
            : seamBefore ?? _passages[^1].SeamAfter;

        var passage = Passage.Create(_passages.Count + 1, writerId, seam, segments);
        _passages.Add(passage);
        return passage;
    }
}
