using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Infrastructure;
using StoryApp.Modules.Identity.Application.AccessTokens;
using StoryApp.Modules.Identity.Application.Sessions;
using StoryApp.Modules.Identity.Application.Users;
using StoryApp.Modules.Identity.Infrastructure.AccessTokens;
using StoryApp.Modules.Identity.Infrastructure.Sessions;
using StoryApp.Modules.Identity.Infrastructure.Users;

namespace StoryApp.Modules.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IdentityModuleDbContext>(configuration, IdentityModuleDbContext.Schema);

        services.AddIdentityCore<StoredUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // The user name is the email address, whose shape the API checks; empty turns Identity's character check off.
                options.User.AllowedUserNameCharacters = "";
                // Length only, no required kinds of characters (the API checks the same rule, plus a maximum).
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<IdentityModuleDbContext>();

        services.AddScoped<IUsers, IdentityUsers>();
        services.AddScoped<IUserSessions, UserSessions>();

        services.AddOptions<AccessTokenOptions>()
            .BindConfiguration(AccessTokenOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        // One instance: the signing key is read once, at startup.
        services.AddSingleton<IAccessTokens, JwtAccessTokens>();

        return services;
    }
}
