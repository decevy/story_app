using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StoryApp.Common.Infrastructure;
using Testcontainers.PostgreSql;
using Xunit;

namespace StoryApp.Testing;

/// <summary>
/// The whole host in Development against a throwaway PostgreSQL that starts empty. The host migrates every module
/// database itself when it starts, as it does on a developer's machine; this factory only starts the container and
/// passes its connection string on. Every integration event the host delivers is also heard by <see cref="HeardEvents"/>.
/// The AI writer's model is <see cref="ChatClient"/>: by default one that never answers, so the AI writer never writes.
/// </summary>
public class HostFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>The PostgreSQL image for every test. Keep the major version equal to deploy/postgres/values.yaml.</summary>
    private const string PostgresImage = "postgres:18";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder(PostgresImage).Build();

    /// <summary>
    /// The model the AI writer asks, in place of the real provider; <see langword="null"/> keeps the real one, with the
    /// model and key from the configuration.
    /// </summary>
    protected virtual IChatClient? ChatClient { get; } = new FakeChatClient(answer: null);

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
        // Every query EF Core runs is logged at Information; in tests that poll, that buries the output that matters.
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Warning");
        builder.ConfigureTestServices(HeardEvents.AddTo);

        if (ChatClient is { } chatClient)
        {
            // The real provider is never asked, but the host still requires a model to start.
            builder.UseSetting("AiWriting:Model", "fake-model");
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton(chatClient)));
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
