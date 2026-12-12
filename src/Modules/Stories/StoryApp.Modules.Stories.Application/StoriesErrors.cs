using ErrorOr;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>
/// The expected outcomes of the Stories module (ADR-0011), with their codes from <see cref="StoriesCodes"/>.
/// </summary>
public static class StoriesErrors
{
    // Two saves from the same loaded story, such as a writer sending twice at once: the first one wins.
    public static Error PassageAlreadyWritten => Error.Conflict(
        StoriesCodes.PassageAlreadyWritten, "Another passage was saved at this place in the story first.");
}
