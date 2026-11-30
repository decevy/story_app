using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Identity.Infrastructure;
using Testcontainers.PostgreSql;
using Xunit;

[assembly: AssemblyFixture(typeof(StoryApp.Modules.Identity.IntegrationTests.TestAppFactory))]

namespace StoryApp.Modules.Identity.IntegrationTests;

/// <summary>
/// The host against a throwaway PostgreSQL, shared by all tests in this project.
/// The database starts empty and gets the module's migrations once. Tests don't clean up,
/// so each test uses its own data (see <see cref="Unique"/>).
/// </summary>
public sealed class TestAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Same major version as deploy/postgres/values.yaml.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:StoryApp", _postgres.GetConnectionString());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
