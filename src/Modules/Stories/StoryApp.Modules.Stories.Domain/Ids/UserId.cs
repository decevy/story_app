using Vogen;

namespace StoryApp.Modules.Stories.Domain.Ids;

/// <summary>
/// The id of a user in Identity. Stories only stores it, taken from the access token,
/// and never creates one, so there is no <c>New()</c>.
/// </summary>
[ValueObject<Guid>]
public readonly partial struct UserId
{
    private static Validation Validate(Guid input) =>
        input == Guid.Empty ? Validation.Invalid("A user id cannot be empty.") : Validation.Ok;
}
