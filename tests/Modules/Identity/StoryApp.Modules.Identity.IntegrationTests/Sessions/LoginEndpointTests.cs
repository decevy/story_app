using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Sessions;

public sealed class LoginEndpointTests(HostFactory factory)
{
    private const string Password = "correct horse battery";

    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LogIn_WithCorrectPassword_Returns200WithAccessTokenAndRefreshCookie()
    {
        var email = await RegisterAsync();

        var response = await LogInAsync(email, Password);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LoginBody>(Ct);
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.ExpiresIn.Should().BeInRange(890, 900);

        var cookie = SetCookieHeaderValue.Parse(response.Headers.GetValues(HeaderNames.SetCookie).Single());
        cookie.Name.ToString().Should().Be("__Secure-refresh_token");
        cookie.Value.ToString().Should().Contain(".");
        cookie.Path.ToString().Should().Be("/api/auth");
        cookie.Secure.Should().BeTrue();
        cookie.HttpOnly.Should().BeTrue();
        cookie.SameSite.Should().Be(Microsoft.Net.Http.Headers.SameSiteMode.Strict);
        cookie.Expires.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(14), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task LogIn_WithWrongPassword_Returns401WithCodeAndNoCookie()
    {
        var email = await RegisterAsync();

        var response = await LogInAsync(email, "wrong password");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.Contains(HeaderNames.SetCookie).Should().BeFalse();
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        problem!.Extensions["code"]!.ToString().Should().Be("identity.invalid_credentials");
    }

    [Fact]
    public async Task LogIn_WithoutPassword_Returns400NamingTheField()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email = Unique.Email() }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.Should().ContainKey("Password");
    }

    private async Task<string> RegisterAsync()
    {
        var email = Unique.Email();
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", new { email, penName = "Eline van der Wardt", password = Password }, Ct);
        response.EnsureSuccessStatusCode();
        return email;
    }

    private Task<HttpResponseMessage> LogInAsync(string email, string password)
        => _client.PostAsJsonAsync("/api/auth/login", new { email, password }, Ct);

    private sealed record LoginBody(string AccessToken, int ExpiresIn);
}
