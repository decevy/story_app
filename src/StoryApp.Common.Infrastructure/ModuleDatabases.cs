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
    /// records it as an <see cref="IModuleDatabase"/> so <see cref="MigrateModuleDatabasesAsync"/> finds it.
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
        services.AddSingleton<IModuleDatabase, ModuleDatabase<TContext>>();

        return services;
    }

    /// <summary>Applies the pending migrations of every module database, one module after the other.</summary>
    public static async Task MigrateModuleDatabasesAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        foreach (var database in scope.ServiceProvider.GetServices<IModuleDatabase>())
        {
            await database.Resolve(scope.ServiceProvider).Database.MigrateAsync(cancellationToken);
        }
    }

    private sealed class ModuleDatabase<TContext> : IModuleDatabase
        where TContext : DbContext
    {
        public DbContext Resolve(IServiceProvider services) => services.GetRequiredService<TContext>();
    }
}

/// <summary>
/// A module's <see cref="DbContext"/>, as registered by <see cref="ModuleDatabases.AddModuleDbContext{TContext}"/>.
/// Every module registers one, so asking for all of them finds every module database.
/// </summary>
public interface IModuleDatabase
{
    /// <summary>The module's <see cref="DbContext"/> from <paramref name="services"/>, which should be a scope.</summary>
    DbContext Resolve(IServiceProvider services);
}
