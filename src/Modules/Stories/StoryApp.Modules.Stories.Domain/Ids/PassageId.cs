using Vogen;

namespace StoryApp.Modules.Stories.Domain.Ids;

[ValueObject<Guid>]
public readonly partial struct PassageId
{
    /// <summary>A new, time-ordered id (UUID version 7), so ids sort by creation and index well.</summary>
    public static PassageId New() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid input) =>
        input == Guid.Empty ? Validation.Invalid("A passage id cannot be empty.") : Validation.Ok;
}
