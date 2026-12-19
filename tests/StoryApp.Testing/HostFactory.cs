using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using StoryApp.Common.Infrastructure;
using Testcontainers.PostgreSql;
using Xunit;

namespace StoryApp.Testing;

/// <summary>
/// The whole host in Development against a throwaway PostgreSQL that starts empty. The host migrates every module
/// database itself when it starts, as it does on a developer's machine; this factory only starts the container and
/// passes its connection string on. Every integration event the host delivers is also heard by <see cref="HeardEvents"/>.
/// </summary>
public class HostFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>The PostgreSQL image for every test. Keep the major version equal to deploy/postgres/values.yaml.</summary>
    private const string PostgresImage = "postgres:18";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder(PostgresImage).Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // Start the host here, once. Left to start on first use of Services, test classes running in parallel can each
        // start a host, and their migrations collide.
        StartServer();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{ModuleDatabases.ConnectionStringName}", _postgres.GetConnectionString());
        builder.ConfigureTestServices(HeardEvents.AddTo);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
