using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using StoryApp.Modules.Identity.Infrastructure.AccessTokens;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Users;

/// <summary>The protected endpoint, and with it the host's token check.</summary>
public sealed class MeEndpointTests(HostFactory factory)
{
    private const string Password = "correct horse battery";

    private readonly HttpClient _client = factory.CreateClient();

    private AccessTokenOptions Options { get; } = factory.Services.GetRequiredService<IOptions<AccessTokenOptions>>().Value;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Me_WithTokenFromLogin_Returns200WithOwnUser()
    {
        var email = Unique.Email();
        var token = await RegisterAndLogInAsync(email, "Eline van der Wardt");

        var response = await GetMeAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<MeBody>(Ct);
        body!.Id.Should().NotBeEmpty();
        body.Email.Should().Be(email);
        body.PenName.Should().Be("Eline van der Wardt");
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await GetMeAsync(token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithExpiredToken_Returns401()
    {
        // Expired well beyond the 30 seconds of clock skew.
        var token = CreateToken(Guid.CreateVersion7(), SigningKey(), expiresAt: DateTimeOffset.UtcNow.AddMinutes(-5));

        var response = await GetMeAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithTokenSignedByAnotherKey_Returns401()
    {
        using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var token = CreateToken(Guid.CreateVersion7(), new ECDsaSecurityKey(otherKey), DateTimeOffset.UtcNow.AddMinutes(15));

        var response = await GetMeAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithValidTokenForUnknownUser_Returns401WithCode()
    {
        var token = CreateToken(Guid.CreateVersion7(), SigningKey(), DateTimeOffset.UtcNow.AddMinutes(15));

        var response = await GetMeAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        problem!.Extensions["code"]!.ToString().Should().Be("identity.unknown_user");
    }

    private async Task<string> RegisterAndLogInAsync(string email, string penName)
    {
        (await _client.PostAsJsonAsync("/api/auth/register", new { email, penName, password = Password }, Ct))
            .EnsureSuccessStatusCode();
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, Ct);
        login.EnsureSuccessStatusCode();
        return (await login.Content.ReadFromJsonAsync<LoginBody>(Ct))!.AccessToken;
    }

    private Task<HttpResponseMessage> GetMeAsync(string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return _client.SendAsync(request, Ct);
    }

    private ECDsaSecurityKey SigningKey()
    {
        var key = ECDsa.Create();
        key.ImportFromPem(Options.SigningKey);
        return new ECDsaSecurityKey(key);
    }

    /// <summary>A token like Identity's, but with a chosen subject, key and expiry.</summary>
    private string CreateToken(Guid subject, SecurityKey key, DateTimeOffset expiresAt) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = subject.ToString() },
            Issuer = Options.Issuer,
            Audience = Options.Audience,
            IssuedAt = expiresAt.AddMinutes(-15).UtcDateTime,
            NotBefore = expiresAt.AddMinutes(-15).UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.EcdsaSha256),
        });

    private sealed record LoginBody(string AccessToken, int ExpiresIn);

    private sealed record MeBody(Guid Id, string Email, string PenName);
}
