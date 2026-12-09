namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// How the text continues across a boundary: after a segment, or before a passage.
/// The names are stored as text, so they must not be renamed.
/// </summary>
public enum Seam
{
    Inline,
    Paragraph,
    Section,

    /// <summary>Starts a new chapter. Only between passages: after a passage's last segment, or before a passage.</summary>
    Chapter,
}
