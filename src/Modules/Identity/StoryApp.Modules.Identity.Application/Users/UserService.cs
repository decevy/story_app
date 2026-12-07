using ErrorOr;

namespace StoryApp.Modules.Identity.Application.Users;

/// <summary>
/// The user itself: creating and reading one (and later, changing it). Signing in and out lives in a separate service.
/// </summary>
public sealed class UserService(IUsers users)
{
    /// <summary>
    /// Creates a user. The API has already checked the shape of the input; the pen name is
    /// cleaned up here, so it is stored the same way however it was typed.
    /// </summary>
    /// <returns>The new user's id, or <see cref="IdentityErrors.EmailInUse"/>.</returns>
    public Task<ErrorOr<UserId>> RegisterAsync(string email, string penName, string password, CancellationToken cancellationToken)
        => users.CreateAsync(email, PenNameRules.Clean(penName), password, cancellationToken);

    /// <returns>The user, or <see cref="IdentityErrors.UnknownUser"/>.</returns>
    public async Task<ErrorOr<User>> GetAsync(UserId id, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(id, cancellationToken);
        if (user is null)
            return IdentityErrors.UnknownUser;

        return user;
    }
}
