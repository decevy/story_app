using StoryApp.Modules.Stories.Domain.Ids;

namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// One writer's turn in a story: its segments in order, and the seam that joins it to the passage before.
/// Only <see cref="Story"/> creates passages, so a passage cannot exist outside the turn order.
/// </summary>
public sealed class Passage
{
    private Passage(PassageId id, int number, WriterId writerId, Seam seamBefore, IReadOnlyList<Segment> segments)
    {
        Id = id;
        Number = number;
        WriterId = writerId;
        SeamBefore = seamBefore;
        Segments = segments;
    }

    public PassageId Id { get; }

    /// <summary>The place of this passage in the story: 1, 2, 3…</summary>
    public int Number { get; }

    public WriterId WriterId { get; }

    public Seam SeamBefore { get; }

    public IReadOnlyList<Segment> Segments { get; }

    internal static Passage Create(int number, WriterId writerId, Seam seamBefore, IEnumerable<Segment> segments)
    {
        // The number comes from Story and the rest is checked by the API, so failing here is a bug.
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        if (!Enum.IsDefined(seamBefore))
        {
            throw new ArgumentOutOfRangeException(nameof(seamBefore), seamBefore, "Unknown seam.");
        }

        Segment[] copy = [.. segments];
        if (copy.Length == 0)
        {
            throw new ArgumentException("A passage needs at least one segment.", nameof(segments));
        }

        return new Passage(PassageId.New(), number, writerId, seamBefore, copy);
    }
}
