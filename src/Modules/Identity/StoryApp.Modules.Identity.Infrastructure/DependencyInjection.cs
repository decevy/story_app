using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Identity.Application.AccessTokens;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application.Sessions;
using StoryApp.Modules.Identity.Infrastructure.AccessTokens;
using StoryApp.Modules.Identity.Infrastructure.Accounts;
using StoryApp.Modules.Identity.Infrastructure.Sessions;

namespace StoryApp.Modules.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("StoryApp")
            ?? throw new InvalidOperationException("Connection string 'StoryApp' is missing.");

        services.AddDbContext<IdentityModuleDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable("__ef_migrations_history", IdentityModuleDbContext.Schema))
            .UseSnakeCaseNamingConvention());

        services.AddIdentityCore<User>(options =>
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

        services.AddScoped<IUserAccounts, UserAccounts>();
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
