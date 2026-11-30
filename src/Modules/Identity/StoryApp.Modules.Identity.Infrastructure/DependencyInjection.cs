using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

        services.AddIdentityCore<User>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<IdentityModuleDbContext>();

        return services;
    }
}
