using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>
/// The account itself: creating one (and later, changing it). Signing in and out lives in a separate service.
/// </summary>
public sealed class AccountService(IUserAccounts accounts)
{
    /// <summary>
    /// Creates an account. The API has already checked the shape of the input; the pen name is
    /// cleaned up here, so it is stored the same way however it was typed.
    /// </summary>
    public Task<UserId> RegisterAsync(string email, string penName, string password, CancellationToken cancellationToken)
        => accounts.CreateAsync(email, PenNameRules.Clean(penName), password, cancellationToken);
}
