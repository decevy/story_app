namespace StoryApp.Modules.Stories.PublicApi;

/// <summary>How the text continues across a boundary: after a segment, or before a passage.</summary>
public enum Seam
{
    Inline,
    Paragraph,
    Section,

    /// <summary>Starts a new chapter. Only between passages.</summary>
    Chapter,
}
