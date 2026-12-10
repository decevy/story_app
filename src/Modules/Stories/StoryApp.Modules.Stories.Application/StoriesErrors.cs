using ErrorOr;

namespace StoryApp.Modules.Stories.Application;

/// <summary>
/// The expected outcomes of the Stories module (ADR-0011). The codes are a contract with the frontend: never rename them.
/// </summary>
public static class StoriesErrors
{
    // Two saves from the same loaded story, such as a writer sending twice at once: the first one wins.
    public static Error PassageAlreadyWritten => Error.Conflict(
        "stories.passage_already_written", "Another passage was saved at this place in the story first.");
}
