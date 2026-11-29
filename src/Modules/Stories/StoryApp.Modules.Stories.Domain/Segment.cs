namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// A piece of text in a passage, and how the text continues after it.
/// Its position in <see cref="Passage.Segments"/> is its order.
/// </summary>
public sealed record Segment
{
    public Segment(string text, Seam seamAfter)
    {
        // Invalid input is stopped by the API; reaching this is a bug, hence the standard exceptions.
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (!Enum.IsDefined(seamAfter))
        {
            throw new ArgumentOutOfRangeException(nameof(seamAfter), seamAfter, "Unknown seam.");
        }

        Text = text;
        SeamAfter = seamAfter;
    }

    public string Text { get; }

    public Seam SeamAfter { get; }
}
