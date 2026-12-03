using ErrorOr;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>The accounts store, implemented with ASP.NET Core Identity in Infrastructure.</summary>
public interface IUserAccounts
{
    /// <summary>Saves a new account and returns its id, or <see cref="IdentityErrors.EmailInUse"/>.</summary>
    Task<ErrorOr<UserId>> CreateAsync(string email, string penName, string password, CancellationToken cancellationToken);
}
