using Vogen;

namespace StoryApp.Modules.Stories.Domain.Ids;

[ValueObject<Guid>]
public readonly partial struct StoryId
{
    /// <summary>A new, time-ordered id (UUID version 7), so ids sort by creation and index well.</summary>
    public static StoryId New() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid input) =>
        input == Guid.Empty ? Validation.Invalid("A story id cannot be empty.") : Validation.Ok;
}
