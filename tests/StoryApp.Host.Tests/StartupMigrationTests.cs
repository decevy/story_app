using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Infrastructure;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Host.Tests;

/// <summary>Each test starts its own host against its own empty database.</summary>
public sealed class StartupMigrationTests
{
    [Fact]
    public async Task Start_InDevelopment_AppliesEveryModuleMigration()
    {
        await using var host = new HostFactory();
        await host.InitializeAsync();

        var modules = await MigrationStateAsync(host);

        modules.Should().NotBeEmpty();
        modules.Should().AllSatisfy(module => module.Pending.Should().BeEmpty(module.Name));
    }

    [Fact]
    public async Task Start_OutsideDevelopment_AppliesNoMigration()
    {
        await using var host = new ProductionHostFactory();
        await host.InitializeAsync();

        var modules = await MigrationStateAsync(host);

        modules.Should().NotBeEmpty();
        modules.Should().AllSatisfy(module => module.Pending.Should().Equal(module.All, module.Name));
    }

    /// <summary>Reads per module database which migrations exist and which are still pending.</summary>
    private static async Task<List<ModuleMigrations>> MigrationStateAsync(HostFactory host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var cancellationToken = TestContext.Current.CancellationToken;

        List<ModuleMigrations> modules = [];
        foreach (var database in scope.ServiceProvider.GetServices<IModuleDatabase>())
        {
            var context = database.Resolve(scope.ServiceProvider);
            var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken);
            modules.Add(new ModuleMigrations(context.GetType().Name, [.. context.Database.GetMigrations()], [.. pending]));
        }

        return modules;
    }

    private sealed record ModuleMigrations(string Name, List<string> All, List<string> Pending);
}
