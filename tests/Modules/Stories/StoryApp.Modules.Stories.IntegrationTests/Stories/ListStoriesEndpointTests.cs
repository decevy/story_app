using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests.Stories;

public sealed class ListStoriesEndpointTests(HostFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListStories_AfterStartingOne_ReturnsItWithIdTitleAndYourTurn()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var started = await StartAsync(client, "The Lighthouse Keeper");

        var response = await client.GetAsync("/api/stories", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var stories = await response.Content.ReadFromJsonAsync<StoryBody[]>(Ct);
        stories.Should().Equal(new StoryBody(started, "The Lighthouse Keeper", IsYourTurn: true));
    }

    [Fact]
    public async Task ListStories_AfterWritingPassage1_IsNotYourTurn()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var started = await StartAsync(client, "The Lighthouse Keeper");
        var written = await client.PostAsJsonAsync(
            $"/api/stories/{started}/passages", new { segments = new[] { new { text = "Rain.", seamAfter = "paragraph" } } }, Ct);
        written.EnsureSuccessStatusCode();

        var stories = await client.GetFromJsonAsync<StoryBody[]>("/api/stories", Ct);

        // Without an AI writer yet (DEC-131), the turn stays with the AI after passage 1.
        stories.Should().Equal(new StoryBody(started, "The Lighthouse Keeper", IsYourTurn: false));
    }

    [Fact]
    public async Task ListStories_AnotherUserStartedOne_LeavesItOut()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var other = await factory.CreateSignedInClientAsync(Ct);
        var mine = await StartAsync(client, "Mine");
        await StartAsync(other, "Theirs");

        var stories = await client.GetFromJsonAsync<StoryBody[]>("/api/stories", Ct);

        stories!.Select(s => s.Id).Should().Equal(mine);
    }

    [Fact]
    public async Task ListStories_SeveralStarted_ReturnsTheNewestFirst()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var first = await StartAsync(client, "First");
        var second = await StartAsync(client, null);
        var third = await StartAsync(client, "Third");

        var stories = await client.GetFromJsonAsync<StoryBody[]>("/api/stories", Ct);

        stories!.Select(s => (s.Id, s.Title)).Should().Equal((third, "Third"), (second, null), (first, "First"));
    }

    [Fact]
    public async Task ListStories_AStory_HasOnlyIdTitleAndIsYourTurn()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        await StartAsync(client, "The Lighthouse Keeper");

        var stories = await client.GetFromJsonAsync<JsonElement>("/api/stories", Ct);

        stories.EnumerateArray().Single().EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("id", "title", "isYourTurn");
    }

    [Fact]
    public async Task ListStories_NoStories_ReturnsAnEmptyList()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);

        var response = await client.GetAsync("/api/stories", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var stories = await response.Content.ReadFromJsonAsync<StoryBody[]>(Ct);
        stories.Should().BeEmpty();
    }

    [Fact]
    public async Task ListStories_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/stories", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static async Task<Guid> StartAsync(HttpClient client, string? title)
    {
        var response = await client.PostAsJsonAsync("/api/stories", new { title }, Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<StoryBody>(Ct);
        return body!.Id;
    }

    private sealed record StoryBody(Guid Id, string? Title, bool IsYourTurn);
}
