using StoryApp.Common;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>The accounts store, implemented with ASP.NET Core Identity in Infrastructure.</summary>
public interface IUserAccounts
{
    /// <summary>Saves a new account and returns its id.</summary>
    /// <exception cref="ConflictException">The email address is already in use.</exception>
    Task<UserId> CreateAsync(string email, string penName, string password, CancellationToken cancellationToken);
}
