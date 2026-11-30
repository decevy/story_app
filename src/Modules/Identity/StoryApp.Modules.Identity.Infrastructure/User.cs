using Microsoft.AspNetCore.Identity;

namespace StoryApp.Modules.Identity.Infrastructure;

/// <summary>
/// An account. <see cref="IdentityUser{TKey}.UserName"/> is the user's pseudonym, visible to others;
/// the email address is for the account only.
/// </summary>
internal sealed class User : IdentityUser<Guid>
{
    public User()
    {
        Id = Guid.CreateVersion7();
    }
}
