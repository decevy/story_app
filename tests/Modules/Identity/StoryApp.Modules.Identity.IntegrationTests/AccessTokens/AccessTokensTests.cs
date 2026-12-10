using System.Security.Cryptography;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using StoryApp.Modules.Identity.Application.AccessTokens;
using StoryApp.Modules.Identity.Application.Users;
using StoryApp.Modules.Identity.Infrastructure.AccessTokens;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.AccessTokens;

public sealed class AccessTokensTests(HostFactory factory)
{
    private IAccessTokens AccessTokens { get; } = factory.Services.GetRequiredService<IAccessTokens>();

    private AccessTokenOptions Options { get; } = factory.Services.GetRequiredService<IOptions<AccessTokenOptions>>().Value;

    [Fact]
    public async Task Issue_CreatesTokenValidWithThePublicKeyAlone()
    {
        var userId = UserId.From(Guid.CreateVersion7());
        var before = DateTimeOffset.UtcNow;

        var token = AccessTokens.Issue(userId);

        var result = await ValidateAsync(token.Value, PublicKey());
        result.IsValid.Should().BeTrue();
        result.Claims[JwtRegisteredClaimNames.Sub].Should().Be(userId.Value.ToString());
        token.ExpiresAt.Should().BeCloseTo(before.AddMinutes(15), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Issue_PutsNothingPersonalInTheToken()
    {
        var token = new JsonWebToken(AccessTokens.Issue(UserId.From(Guid.CreateVersion7())).Value);

        token.Alg.Should().Be(SecurityAlgorithms.EcdsaSha256);
        token.Claims.Select(claim => claim.Type).Should().BeEquivalentTo("sub", "iss", "aud", "iat", "nbf", "exp");
    }

    [Fact]
    public async Task Issue_CreatesTokenInvalidWithAnotherKey()
    {
        using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var token = AccessTokens.Issue(UserId.From(Guid.CreateVersion7()));

        var result = await ValidateAsync(token.Value, new ECDsaSecurityKey(otherKey));
        result.IsValid.Should().BeFalse();
    }

    /// <summary>The public half of the configured key: all a service that checks tokens would get.</summary>
    private ECDsaSecurityKey PublicKey()
    {
        using var privateKey = ECDsa.Create();
        privateKey.ImportFromPem(Options.SigningKey);
        return new ECDsaSecurityKey(ECDsa.Create(privateKey.ExportParameters(includePrivateParameters: false)));
    }

    private Task<TokenValidationResult> ValidateAsync(string token, SecurityKey key) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = key,
        });
}
