using System.Net.Http.Headers;

namespace StoryApp.Testing;

/// <summary>
/// Clients for a new, signed-in user, made through the real <c>/api/auth</c> endpoints, so tests of other modules
/// need nothing from Identity's inside.
/// </summary>
public static class SignedInClients
{
    private const string Password = "correct horse battery";

    /// <summary>Registers a user no other test uses, logs them in, and returns a client that sends their access token.</summary>
    public static async Task<HttpClient> CreateSignedInClientAsync(this HostFactory factory, CancellationToken cancellationToken)
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@example.test";

        (await client.PostAsJsonAsync("/api/auth/register", new { email, penName = "Test Writer", password = Password }, cancellationToken))
            .EnsureSuccessStatusCode();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, cancellationToken);
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<LoginBody>(cancellationToken);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }

    private sealed record LoginBody(string AccessToken);
}
