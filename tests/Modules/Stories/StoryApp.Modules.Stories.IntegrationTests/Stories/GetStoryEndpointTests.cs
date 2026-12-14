using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests.Stories;

public sealed class GetStoryEndpointTests(HostFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetStory_JustStarted_ReturnsItsWritersInTurnOrderAndNoPassages()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var started = await StartStoryAsync(client);

        var response = await client.GetAsync(StoryUrl(started.Id), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var story = await response.Content.ReadFromJsonAsync<StoryBody>(Ct);
        story!.Id.Should().Be(started.Id);
        story.Title.Should().Be("The Lighthouse Keeper");
        story.IsYourTurn.Should().BeTrue();
        story.Writers.Select(w => (w.Kind, w.IsYou)).Should().Equal(("human", true), ("ai", false));
        story.Writers.Select(w => w.Id).Should().Equal(started.Writers.Select(w => w.Id));
        story.Passages.Should().BeEmpty();
    }

    [Fact]
    public async Task GetStory_AfterWritingAPassage_ReturnsItWithYourWriterAndNotYourTurn()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var started = await StartStoryAsync(client);
        await WritePassageAsync(client, started.Id, new
        {
            segments = new[]
            {
                new { text = "The lamp went out at midnight.", seamAfter = "inline" },
                new { text = "Nobody climbed the stairs to light it.", seamAfter = "paragraph" },
            },
        });

        var story = await client.GetFromJsonAsync<StoryBody>(StoryUrl(started.Id), Ct);

        story!.IsYourTurn.Should().BeFalse();
        var passage = story.Passages.Should().ContainSingle().Subject;
        passage.Number.Should().Be(1);
        passage.WriterId.Should().Be(story.Writers.Single(w => w.IsYou).Id);
        passage.SeamBefore.Should().Be("chapter");
        passage.Segments.Should().Equal(
            new SegmentBody("The lamp went out at midnight.", "inline"),
            new SegmentBody("Nobody climbed the stairs to light it.", "paragraph"));
    }

    [Fact]
    public async Task GetStory_AStory_HasOnlyTheFieldsOfTheContract()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var started = await StartStoryAsync(client);
        await WritePassageAsync(client, started.Id, new { segments = new[] { new { text = "Rain.", seamAfter = "paragraph" } } });

        var story = await client.GetFromJsonAsync<JsonElement>(StoryUrl(started.Id), Ct);

        Names(story).Should().BeEquivalentTo("id", "title", "isYourTurn", "writers", "passages");
        Names(story.GetProperty("writers")[0]).Should().BeEquivalentTo("id", "kind", "isYou");
        var passage = story.GetProperty("passages")[0];
        Names(passage).Should().BeEquivalentTo("number", "writerId", "seamBefore", "segments");
        Names(passage.GetProperty("segments")[0]).Should().BeEquivalentTo("text", "seamAfter");
    }

    [Fact]
    public async Task GetStory_UnknownStory_Returns404()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);

        var response = await client.GetAsync(StoryUrl(Guid.CreateVersion7()), Ct);

        await ShouldBeNotFoundAsync(response);
    }

    [Fact]
    public async Task GetStory_StoryOfAnotherUser_Returns404()
    {
        var owner = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(owner);
        var stranger = await factory.CreateSignedInClientAsync(Ct);

        var response = await stranger.GetAsync(StoryUrl(story.Id), Ct);

        await ShouldBeNotFoundAsync(response);
    }

    [Fact]
    public async Task GetStory_WithoutToken_Returns401()
    {
        var owner = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(owner);

        var response = await factory.CreateClient().GetAsync(StoryUrl(story.Id), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static IEnumerable<string> Names(JsonElement element) => element.EnumerateObject().Select(p => p.Name);

    private static async Task ShouldBeNotFoundAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(Ct);
        problem!.Code.Should().Be("stories.story_not_found");
    }

    private static string StoryUrl(Guid storyId) => $"/api/stories/{storyId}";

    private static async Task WritePassageAsync(HttpClient client, Guid storyId, object body)
    {
        var response = await client.PostAsJsonAsync($"{StoryUrl(storyId)}/passages", body, Ct);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<StoryBody> StartStoryAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/stories", new { title = "The Lighthouse Keeper" }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StoryBody>(Ct))!;
    }

    private sealed record ProblemBody(string Code);

    private sealed record StoryBody(Guid Id, string? Title, bool IsYourTurn, WriterBody[] Writers, PassageBody[] Passages);

    private sealed record WriterBody(Guid Id, string Kind, bool IsYou);

    private sealed record PassageBody(int Number, Guid WriterId, string SeamBefore, SegmentBody[] Segments);

    private sealed record SegmentBody(string Text, string SeamAfter);
}
