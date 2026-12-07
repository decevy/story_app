using ErrorOr;

namespace StoryApp.Modules.Identity.Application.Users;

/// <summary>The users store, implemented with ASP.NET Core Identity in Infrastructure.</summary>
public interface IUsers
{
    /// <summary>Saves a new user and returns its id, or <see cref="IdentityErrors.EmailInUse"/>.</summary>
    Task<ErrorOr<UserId>> CreateAsync(string email, string penName, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Checks the password of the user with this email address, counting failures towards a lockout.
    /// Returns the user's id, or <see cref="IdentityErrors.InvalidCredentials"/> (unknown address or wrong
    /// password, deliberately the same) or <see cref="IdentityErrors.LockedOut"/>.
    /// </summary>
    Task<ErrorOr<UserId>> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>The user with this id, or <c>null</c> if there is none.</summary>
    Task<User?> FindAsync(UserId id, CancellationToken cancellationToken);
}
