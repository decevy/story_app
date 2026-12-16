using ErrorOr;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Application;

/// <summary>
/// The expected outcomes of the Stories module (ADR-0011), with their codes from <see cref="StoriesCodes"/>.
/// </summary>
public static class StoriesErrors
{
    // Also for a story the user does not write in, so the answer never tells whether a story exists (ADR-0011).
    public static Error StoryNotFound => Error.NotFound(StoriesCodes.StoryNotFound, "There is no story with this id that you write in.");

    // A client that did nothing wrong can run into this (a second device, a retry), so it is an expected outcome and
    // not a broken rule (ADR-0011); the domain still guards the turn order.
    public static Error NotYourTurn => Error.Conflict(StoriesCodes.NotYourTurn, "It is not your turn in this story.");

    // Two saves from the same loaded story, such as a writer sending twice at once: the first one wins.
    public static Error PassageAlreadyWritten => Error.Conflict(
        StoriesCodes.PassageAlreadyWritten, "Another passage was saved at this place in the story first.");
}
