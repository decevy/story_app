using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace StoryApp.Common.Infrastructure;

/// <summary>
/// Sets up each module's <see cref="DbContext"/> the same way: one shared PostgreSQL database, the module's own
/// schema, snake_case names, and the migration history in that schema (ADR-0002).
/// </summary>
public static class ModuleDatabases
{
    public const string ConnectionStringName = "StoryApp";

    private const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>
    /// Registers <typeparamref name="TContext"/> for the module whose tables live in <paramref name="schema"/>, and
    /// records it as a <see cref="ModuleDatabase"/> so <see cref="MigrateModuleDatabasesAsync"/> finds it.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is missing.");

        services.AddDbContext<TContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, schema))
            .UseSnakeCaseNamingConvention());
        services.AddSingleton(new ModuleDatabase(typeof(TContext)));

        return services;
    }

    /// <summary>Applies the pending migrations of every module database, one module after the other.</summary>
    public static async Task MigrateModuleDatabasesAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        foreach (var database in scope.ServiceProvider.GetServices<ModuleDatabase>())
        {
            await database.Resolve(scope.ServiceProvider).Database.MigrateAsync(cancellationToken);
        }
    }
}

/// <summary>A module's <see cref="DbContext"/>, as registered by <see cref="ModuleDatabases.AddModuleDbContext{TContext}"/>.</summary>
public sealed record ModuleDatabase(Type ContextType)
{
    /// <summary>The module's <see cref="DbContext"/> from <paramref name="services"/>, which should be a scope.</summary>
    public DbContext Resolve(IServiceProvider services) => (DbContext)services.GetRequiredService(ContextType);
}
