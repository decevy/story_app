using Microsoft.AspNetCore.Identity;

namespace StoryApp.Modules.Identity.Infrastructure.Accounts;

/// <summary>
/// An account. <see cref="PenName"/> is the name others see; it does not have to be unique.
/// <see cref="IdentityUser{TKey}.UserName"/> holds the email address, because Identity needs a unique
/// user name; the email address is for the account only.
/// </summary>
internal sealed class User : IdentityUser<Guid>
{
    public User()
    {
        Id = Guid.CreateVersion7();
    }

    public required string PenName { get; set; }
}
