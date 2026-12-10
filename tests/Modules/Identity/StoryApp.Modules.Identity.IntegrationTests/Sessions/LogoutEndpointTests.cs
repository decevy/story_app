using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Net.Http.Headers;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Sessions;

public sealed class LogoutEndpointTests(HostFactory factory)
{
    private const string Password = "correct horse battery";
    private const string CookieName = "__Secure-refresh_token";

    // Cookies by hand: the test server speaks http, and a client with a cookie jar would never send a Secure cookie.
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Logout_WithCookieFromLogin_Returns204AndDeletesCookie()
    {
        var cookie = await LogInAsync();

        var response = await PostAsync("/api/auth/logout", cookie);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        ShouldDeleteCookie(response);
    }

    [Fact]
    public async Task Logout_ThenRefreshWithSameCookie_Returns401()
    {
        var cookie = await LogInAsync();
        (await PostAsync("/api/auth/logout", cookie)).EnsureSuccessStatusCode();

        var response = await PostAsync("/api/auth/refresh", cookie);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-token")]
    public async Task Logout_WithoutValidCookie_StillReturns204AndDeletesCookie(string? cookie)
    {
        var response = await PostAsync("/api/auth/logout", cookie);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        ShouldDeleteCookie(response);
    }

    // Deleting a cookie is setting it empty, with an expiry in the past, on the same path.
    private static void ShouldDeleteCookie(HttpResponseMessage response)
    {
        var cookie = SetCookieHeaderValue.Parse(response.Headers.GetValues(HeaderNames.SetCookie).Single());
        cookie.Name.ToString().Should().Be(CookieName);
        cookie.Value.ToString().Should().BeEmpty();
        cookie.Expires.Should().BeBefore(DateTimeOffset.UtcNow);
        cookie.Path.ToString().Should().Be("/api/auth");
    }

    private async Task<string> LogInAsync()
    {
        var email = Unique.Email();
        (await _client.PostAsJsonAsync("/api/auth/register", new { email, penName = "Tomasz Brandt", password = Password }, Ct))
            .EnsureSuccessStatusCode();
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, Ct);
        login.EnsureSuccessStatusCode();
        return SetCookieHeaderValue.Parse(login.Headers.GetValues(HeaderNames.SetCookie).Single()).Value.ToString();
    }

    private Task<HttpResponseMessage> PostAsync(string path, string? cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (cookie is not null)
        {
            request.Headers.Add(HeaderNames.Cookie, $"{CookieName}={cookie}");
        }

        return _client.SendAsync(request, Ct);
    }
}
