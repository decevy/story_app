namespace StoryApp.Modules.Stories.IntegrationEvents;

/// <summary>Whether a writer is a person or the AI writer. A broker will carry the names, so they must not be renamed.</summary>
public enum WriterKind
{
    Human,
    Ai,
}
