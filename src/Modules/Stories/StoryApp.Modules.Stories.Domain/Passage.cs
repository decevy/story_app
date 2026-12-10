namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// One writer's turn in a story: its segments in order, and the seam that joins it to the passage before.
/// Only <see cref="Story"/> creates passages, so a passage cannot exist outside the turn order.
/// </summary>
public sealed class Passage
{
    private readonly List<Segment> _segments = [];

    // Without the segments, so storage can build a passage the same way and add its segments itself.
    private Passage(PassageId id, StoryId storyId, int number, WriterId writerId, Seam seamBefore)
    {
        Id = id;
        StoryId = storyId;
        Number = number;
        WriterId = writerId;
        SeamBefore = seamBefore;
    }

    public PassageId Id { get; }

    /// <summary>The story this passage belongs to.</summary>
    public StoryId StoryId { get; }

    /// <summary>The place of this passage in the story: 1, 2, 3…</summary>
    public int Number { get; }

    public WriterId WriterId { get; }

    /// <summary>
    /// The seam that joins this passage to the one before: always stored, already resolved by <see cref="Story.WritePassage"/>.
    /// <see cref="Seam.Chapter"/> for the first passage.
    /// </summary>
    public Seam SeamBefore { get; }

    public IReadOnlyList<Segment> Segments => _segments;

    /// <summary>How the text continues after this passage: the seam after its last segment.</summary>
    public Seam SeamAfter => Segments[^1].SeamAfter;

    internal static Passage Create(StoryId storyId, int number, WriterId writerId, Seam seamBefore, IEnumerable<Segment> segments)
    {
        // The number comes from Story and the rest is checked by the API, so failing here is a bug.
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        if (!Enum.IsDefined(seamBefore))
        {
            throw new ArgumentOutOfRangeException(nameof(seamBefore), seamBefore, "Unknown seam.");
        }

        var passage = new Passage(PassageId.New(), storyId, number, writerId, seamBefore);
        passage._segments.AddRange(segments);
        if (passage._segments.Count == 0)
        {
            throw new ArgumentException("A passage needs at least one segment.", nameof(segments));
        }

        return passage;
    }
}
