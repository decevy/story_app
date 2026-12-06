using ErrorOr;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application.Accounts;

/// <summary>
/// The account itself: creating and reading one (and later, changing it). Signing in and out lives in a separate service.
/// </summary>
public sealed class AccountService(IUserAccounts accounts)
{
    /// <summary>
    /// Creates an account. The API has already checked the shape of the input; the pen name is
    /// cleaned up here, so it is stored the same way however it was typed.
    /// </summary>
    /// <returns>The new account's id, or <see cref="IdentityErrors.EmailInUse"/>.</returns>
    public Task<ErrorOr<UserId>> RegisterAsync(string email, string penName, string password, CancellationToken cancellationToken)
        => accounts.CreateAsync(email, PenNameRules.Clean(penName), password, cancellationToken);

    /// <returns>The account, or <see cref="IdentityErrors.UnknownUser"/>.</returns>
    public async Task<ErrorOr<Account>> GetAsync(UserId id, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(id, cancellationToken);
        if (account is null)
            return IdentityErrors.UnknownUser;

        return account;
    }
}
