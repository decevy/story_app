namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// Whether a writer is a person or the AI. The values are stored, so they are fixed and must not be renumbered.
/// </summary>
public enum WriterKind
{
    Human = 0,
    Ai = 1,
}
