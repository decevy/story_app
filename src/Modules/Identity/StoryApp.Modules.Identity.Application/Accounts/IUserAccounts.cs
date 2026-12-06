using ErrorOr;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application.Accounts;

/// <summary>The accounts store, implemented with ASP.NET Core Identity in Infrastructure.</summary>
public interface IUserAccounts
{
    /// <summary>Saves a new account and returns its id, or <see cref="IdentityErrors.EmailInUse"/>.</summary>
    Task<ErrorOr<UserId>> CreateAsync(string email, string penName, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Checks the password of the account with this email address, counting failures towards a lockout.
    /// Returns the account's id, or <see cref="IdentityErrors.InvalidCredentials"/> (unknown address or wrong
    /// password, deliberately the same) or <see cref="IdentityErrors.LockedOut"/>.
    /// </summary>
    Task<ErrorOr<UserId>> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>The account with this id, or <c>null</c> if there is none.</summary>
    Task<Account?> FindAsync(UserId id, CancellationToken cancellationToken);
}
