using StoryApp.Common.Domain;

namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// A story written in turns. Its writers take turns in a fixed order, starting with the first.
/// The story is the only way to write a passage, so the turn order cannot be bypassed.
/// </summary>
/// <remarks>
/// The story does not hold its passages. Its rules need only two facts about them: how many there are (for the turn
/// and the next number) and the seam after the last one (for the chapter rules). It keeps those two itself, so writing
/// a passage never loads the ones before; <see cref="WritePassage"/> returns the new passage for the caller to store,
/// and passages are read elsewhere. <see cref="Passage"/> still belongs to the story, because only the story creates one.
/// </remarks>
public sealed class Story
{
    private readonly List<Writer> _writers = [];

    // Without the writers, so storage can build a story the same way and add its writers itself.
    private Story(StoryId id, string? title)
    {
        Id = id;
        Title = title;
    }

    public StoryId Id { get; }

    /// <summary>The story's title; <see langword="null"/> while it has none, so writing can start without one.</summary>
    public string? Title { get; }

    /// <summary>The writers in turn order.</summary>
    public IReadOnlyList<Writer> Writers => _writers;

    /// <summary>How many passages the story has; the next one gets this plus one as its number.</summary>
    public int PassageCount { get; private set; }

    /// <summary>How the text continues after the last passage; <see langword="null"/> while the story has none.</summary>
    public Seam? SeamAfterLastPassage { get; private set; }

    /// <summary>The writer whose turn it is: round-robin over <see cref="Writers"/>, one passage per turn.</summary>
    public Writer CurrentWriter => Writers[PassageCount % Writers.Count];

    /// <summary>
    /// Starts a story. The order of <paramref name="writers"/> is the turn order. A blank
    /// <paramref name="title"/> counts as none, so a story without a title always has <see langword="null"/>.
    /// </summary>
    /// <exception cref="DomainException">No human writer, more than one AI writer, or a user twice.</exception>
    public static Story Create(string? title, IEnumerable<Writer> writers)
    {
        title = string.IsNullOrWhiteSpace(title) ? null : title;

        Writer[] writersCopy = [.. writers];
        DomainException.ThrowIf(
            writersCopy.Count(w => w.Kind == WriterKind.Ai) > 1, StoriesCodes.TooManyAiWriters, "A story can have at most one AI writer.");

        var userIds = writersCopy.Where(w => w.UserId is not null).Select(w => w.UserId).ToList();
        DomainException.ThrowIf(userIds.Count == 0, StoriesCodes.NoHumanWriter, "A story needs at least one human writer.");
        DomainException.ThrowIf(
            userIds.Count != userIds.Distinct().Count(), StoriesCodes.UserAlreadyWriter, "A user can be a writer in a story only once.");

        var story = new Story(StoryId.New(), title);
        foreach (var (position, writer) in writersCopy.Index())
        {
            writer.StoryId = story.Id;
            writer.Position = position;
        }

        story._writers.AddRange(writersCopy);
        return story;
    }

    /// <summary>
    /// Adds the next passage, written by <paramref name="writerId"/>, and returns it for the caller to store.
    /// The turn then moves to the next writer.
    /// </summary>
    /// <remarks>
    /// <paramref name="seamBefore"/> is how this passage joins the one before. <see langword="null"/> takes over the seam
    /// after the last segment of the previous passage; a value overrides it. The first passage always starts with
    /// <see cref="Seam.Chapter"/>, whatever is passed. A previous passage that ends with <see cref="Seam.Chapter"/> has
    /// ended its chapter, so this passage opens the next one and cannot override that.
    /// </remarks>
    /// <exception cref="DomainException">
    /// The writer is not in this story, it is not their turn, a segment other than the last ends with
    /// <see cref="Seam.Chapter"/>, or <paramref name="seamBefore"/> overrides a chapter ending.
    /// </exception>
    public Passage WritePassage(WriterId writerId, Seam? seamBefore, IEnumerable<Segment> segments)
    {
        // The shape of the input first, so the same bad input always gets the same answer, whatever the story's state.
        // The API checks it already, so failing here is a bug.
        if (seamBefore is { } given && !Enum.IsDefined(given))
            throw new ArgumentOutOfRangeException(nameof(seamBefore), seamBefore, "Unknown seam.");

        Segment[] segmentsCopy = [.. segments];
        if (segmentsCopy.Length == 0)
            throw new ArgumentException("A passage needs at least one segment.", nameof(segments));

        DomainException.ThrowIf(!Writers.Any(w => w.Id == writerId), StoriesCodes.WriterNotInStory, "This writer is not in this story.");
        DomainException.ThrowIf(CurrentWriter.Id != writerId, StoriesCodes.NotYourTurn, "It is not this writer's turn.");

        DomainException.ThrowIf(
            segmentsCopy.SkipLast(1).Any(s => s.SeamAfter == Seam.Chapter),
            StoriesCodes.ChapterInsidePassage,
            "A chapter can only start between passages, not inside one.");

        DomainException.ThrowIf(
            SeamAfterLastPassage == Seam.Chapter && seamBefore is not null and not Seam.Chapter,
            StoriesCodes.ChapterEndingOverridden,
            "The previous passage ended the chapter, so this passage must open a new one.");

        var seam = SeamAfterLastPassage is { } seamAfterLast
            ? seamBefore ?? seamAfterLast
            : Seam.Chapter;

        var passage = Passage.Create(Id, PassageCount + 1, writerId, seam, segmentsCopy);
        PassageCount = passage.Number;
        SeamAfterLastPassage = passage.SeamAfter;
        return passage;
    }
}
