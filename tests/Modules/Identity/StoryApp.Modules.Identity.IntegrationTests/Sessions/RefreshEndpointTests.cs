using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Net.Http.Headers;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Sessions;

public sealed class RefreshEndpointTests(HostFactory factory)
{
    private const string Password = "correct horse battery";
    private const string CookieName = "__Secure-refresh_token";

    // Cookies by hand: the test server speaks http, and a client with a cookie jar would never send a Secure cookie.
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refresh_WithCookieFromLogin_Returns200WithNewAccessTokenAndNewCookie()
    {
        var loginCookie = await LogInAsync();

        var response = await RefreshAsync(loginCookie);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TokenBody>(Ct);
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.ExpiresIn.Should().BeInRange(890, 900);

        var cookie = SetCookie(response);
        cookie.Value.ToString().Should().NotBe(loginCookie);
        cookie.Path.ToString().Should().Be("/api/auth");
        cookie.HttpOnly.Should().BeTrue();
        cookie.Secure.Should().BeTrue();
    }

    [Fact]
    public async Task Refresh_WithInvalidCookie_Returns401WithCodeAndDeletesCookie()
    {
        var response = await RefreshAsync("not-a-token");

        await ShouldBeInvalidAsync(response);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401WithCodeAndDeletesCookie()
    {
        var response = await RefreshAsync(cookie: null);

        await ShouldBeInvalidAsync(response);
    }

    [Fact]
    public async Task Refresh_WithReplacedCookie_Returns401()
    {
        var loginCookie = await LogInAsync();
        (await RefreshAsync(loginCookie)).EnsureSuccessStatusCode();

        var response = await RefreshAsync(loginCookie);

        await ShouldBeInvalidAsync(response);
    }

    private static async Task ShouldBeInvalidAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        problem!.Extensions["code"]!.ToString().Should().Be("identity.invalid_refresh_token");

        // Deleting a cookie is setting it empty, with an expiry in the past, on the same path.
        var cookie = SetCookie(response);
        cookie.Value.ToString().Should().BeEmpty();
        cookie.Expires.Should().BeBefore(DateTimeOffset.UtcNow);
        cookie.Path.ToString().Should().Be("/api/auth");
    }

    private async Task<string> LogInAsync()
    {
        var email = Unique.Email();
        (await _client.PostAsJsonAsync("/api/auth/register", new { email, penName = "Henrik Solberg", password = Password }, Ct))
            .EnsureSuccessStatusCode();
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, Ct);
        login.EnsureSuccessStatusCode();
        return SetCookie(login).Value.ToString();
    }

    private Task<HttpResponseMessage> RefreshAsync(string? cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        if (cookie is not null)
        {
            request.Headers.Add(HeaderNames.Cookie, $"{CookieName}={cookie}");
        }

        return _client.SendAsync(request, Ct);
    }

    private static SetCookieHeaderValue SetCookie(HttpResponseMessage response) =>
        SetCookieHeaderValue.Parse(response.Headers.GetValues(HeaderNames.SetCookie).Single());

    private sealed record TokenBody(string AccessToken, int ExpiresIn);
}
