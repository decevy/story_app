using Vogen;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>The id of a session. It is also the first half of the session's refresh token.</summary>
[ValueObject<Guid>]
public readonly partial struct SessionId
{
    public static SessionId New() => From(Guid.CreateVersion7());

    private static Validation Validate(Guid input) =>
        input == Guid.Empty ? Validation.Invalid("A session id cannot be empty.") : Validation.Ok;
}
