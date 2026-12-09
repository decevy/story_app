namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// Whether a writer is a person or the AI. The names are stored as text, so they must not be renamed.
/// </summary>
public enum WriterKind
{
    Human,
    Ai,
}
