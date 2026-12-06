using ErrorOr;

namespace StoryApp.Modules.Identity.Application;

/// <summary>
/// The expected outcomes of the Identity module (ADR-0011). The codes are a contract with the frontend: never rename them.
/// </summary>
public static class IdentityErrors
{
    public static Error EmailInUse => Error.Conflict("identity.email_in_use", "The email address is already in use.");

    public static Error InvalidCredentials =>
        Error.Unauthorized("identity.invalid_credentials", "The email address or password is incorrect.");

    public static Error LockedOut =>
        Error.Unauthorized("identity.locked_out", "Too many failed attempts. Try again later.");

    // A valid token whose account no longer exists: the token stands for no one, so the client is logged out.
    public static Error UnknownUser =>
        Error.Unauthorized("identity.unknown_user", "The account no longer exists.");

    // Missing, malformed, unknown, expired or reused: one answer, so a caller learns nothing about which.
    public static Error InvalidRefreshToken =>
        Error.Unauthorized("identity.invalid_refresh_token", "The refresh token is invalid or expired.");
}
