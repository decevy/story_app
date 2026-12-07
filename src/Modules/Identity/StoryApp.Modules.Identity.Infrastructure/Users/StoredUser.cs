using Microsoft.AspNetCore.Identity;

namespace StoryApp.Modules.Identity.Infrastructure.Users;

/// <summary>
/// A user as ASP.NET Core Identity stores it. <see cref="PenName"/> is the name others see; it does not have
/// to be unique. <see cref="IdentityUser{TKey}.UserName"/> holds the email address, because Identity needs a
/// unique user name; the email address is for signing in only.
/// </summary>
internal sealed class StoredUser : IdentityUser<Guid>
{
    public StoredUser()
    {
        Id = Guid.CreateVersion7();
    }

    public required string PenName { get; set; }
}
