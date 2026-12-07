using Vogen;

namespace StoryApp.Modules.Identity.Application.Users;

/// <summary>The id of a user. Infrastructure creates it when the user is saved.</summary>
[ValueObject<Guid>]
public readonly partial struct UserId
{
    private static Validation Validate(Guid input) =>
        input == Guid.Empty ? Validation.Invalid("A user id cannot be empty.") : Validation.Ok;
}
