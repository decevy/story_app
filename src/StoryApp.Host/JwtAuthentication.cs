using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace StoryApp.Host;

/// <summary>
/// Checks the access token on every request, with the public key only, as any other service that trusts
/// Identity's tokens would (ADR-0012). Every endpoint needs a valid token unless it says <c>AllowAnonymous</c>.
/// </summary>
internal static class JwtAuthentication
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtValidationOptions>()
            .BindConfiguration(JwtValidationOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtValidationOptions>>((bearer, jwt) =>
            {
                var publicKey = ECDsa.Create();
                publicKey.ImportFromPem(jwt.Value.PublicKey);

                // Keep claim names as they are in the token: "sub" stays "sub".
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = new ECDsaSecurityKey(publicKey),
                    ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
                    // The default is 5 minutes; servers in sync need far less.
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }
}
