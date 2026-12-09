using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using StoryApp.Common.Infrastructure;
using Testcontainers.PostgreSql;
using Xunit;

namespace StoryApp.Host.Tests;

/// <summary>
/// The whole host in Development against a throwaway PostgreSQL that starts empty.
/// The host starts on first use of <see cref="WebApplicationFactory{TEntryPoint}.Services"/> or a client.
/// </summary>
public class HostFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Same major version as deploy/postgres/values.yaml.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public async ValueTask InitializeAsync() => await _postgres.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{ModuleDatabases.ConnectionStringName}", _postgres.GetConnectionString());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// The host in Production. Without appsettings.Development.json it has no signing key, so it gets a fresh one.
/// </summary>
public sealed class ProductionHostFactory : HostFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment(Environments.Production);

        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        builder.UseSetting("Identity:AccessTokens:SigningKey", key.ExportECPrivateKeyPem());
        builder.UseSetting("Authentication:Jwt:PublicKey", key.ExportSubjectPublicKeyInfoPem());
    }
}
