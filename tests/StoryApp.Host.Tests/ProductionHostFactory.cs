using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using StoryApp.Testing;

namespace StoryApp.Host.Tests;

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
