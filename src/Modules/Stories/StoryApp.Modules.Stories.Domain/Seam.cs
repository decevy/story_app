namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// How the text continues across a boundary: after a segment, or before a passage.
/// The values are stored, so they are fixed and must not be renumbered.
/// </summary>
public enum Seam
{
    Inline = 0,
    Paragraph = 1,
    Section = 2,

    /// <summary>Starts a new chapter. Only between passages: after a passage's last segment, or before a passage.</summary>
    Chapter = 3,
}
