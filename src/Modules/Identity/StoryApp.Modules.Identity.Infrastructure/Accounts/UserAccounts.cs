using ErrorOr;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application.Ids;
using StoryApp.Modules.Identity.Application;

namespace StoryApp.Modules.Identity.Infrastructure.Accounts;

internal sealed class UserAccounts(UserManager<User> userManager, IdentityModuleDbContext db) : IUserAccounts
{
    // The user name is the email address, so a taken address is reported under both codes.
    private static readonly string[] _emailInUseCodes =
        [nameof(IdentityErrorDescriber.DuplicateEmail), nameof(IdentityErrorDescriber.DuplicateUserName)];

    public async Task<ErrorOr<UserId>> CreateAsync(string email, string penName, string password, CancellationToken cancellationToken)
    {
        var user = new User { UserName = email, Email = email, PenName = penName };

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two registrations at the same moment: both passed Identity's check, the database stopped the second.
            return IdentityErrors.EmailInUse;
        }

        if (result.Errors.Any(error => _emailInUseCodes.Contains(error.Code)))
        {
            return IdentityErrors.EmailInUse;
        }

        // Anything else Identity rejects, the API should have caught first: a bug, so a 500.
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity rejected a new user: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }

        return UserId.From(user.Id);
    }

    public async Task<ErrorOr<UserId>> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken)
    {
        // The same checks as Identity's SignInManager.CheckPasswordSignInAsync, which lives in ASP.NET Core itself.
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return IdentityErrors.InvalidCredentials;
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return IdentityErrors.LockedOut;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Counts the failure; the last allowed one locks the account.
            await userManager.AccessFailedAsync(user);
            return await userManager.IsLockedOutAsync(user) ? IdentityErrors.LockedOut : IdentityErrors.InvalidCredentials;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return UserId.From(user.Id);
    }

    // A projection: only these three columns are read, and nothing is tracked.
    public Task<Account?> FindAsync(UserId id, CancellationToken cancellationToken)
        => db.Users
            .Where(user => user.Id == id.Value)
            .Select(user => new Account(UserId.From(user.Id), user.Email!, user.PenName))
            .SingleOrDefaultAsync(cancellationToken);
}
