using System.Net;
using System.Text;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests.Stories;

public sealed class WritePassageEndpointTests(HostFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WritePassage_FirstPassage_Returns201WithThePassage()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        var response = await WritePassageAsync(client, story.Id, new
        {
            segments = new[]
            {
                new { text = "The lamp went out at midnight.", seamAfter = "inline" },
                new { text = "Nobody climbed the stairs to light it.", seamAfter = "paragraph" },
            },
        }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var passage = await response.Content.ReadFromJsonAsync<PassageBody>(Ct);
        passage!.Number.Should().Be(1);
        passage.WriterId.Should().Be(story.Writers.Single(w => w.IsYou).Id);
        passage.SeamBefore.Should().Be("chapter");
        passage.Segments.Should().Equal(
            new SegmentBody("The lamp went out at midnight.", "inline"),
            new SegmentBody("Nobody climbed the stairs to light it.", "paragraph"));
    }

    [Fact]
    public async Task WritePassage_UnknownStory_Returns404()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);

        var response = await WritePassageAsync(client, Guid.CreateVersion7(), OneParagraph(), Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "stories.story_not_found");
    }

    [Fact]
    public async Task WritePassage_StoryOfAnotherUser_Returns404()
    {
        var owner = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(owner);
        var stranger = await factory.CreateSignedInClientAsync(Ct);

        var response = await WritePassageAsync(stranger, story.Id, OneParagraph(), Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "stories.story_not_found");
    }

    [Fact]
    public async Task WritePassage_NotYourTurn_Returns409()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);
        (await WritePassageAsync(client, story.Id, OneParagraph(), Ct)).EnsureSuccessStatusCode();

        // The test host's model never answers, so the turn stays with the AI writer after passage 1.
        var response = await WritePassageAsync(client, story.Id, OneParagraph(), Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "stories.not_your_turn");
    }

    [Fact]
    public async Task WritePassage_ChapterSeamInsideThePassage_Returns422WithTheRule()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        var response = await WritePassageAsync(client, story.Id, new
        {
            segments = new[]
            {
                new { text = "And so the first winter ended.", seamAfter = "chapter" },
                new { text = "Spring came late.", seamAfter = "paragraph" },
            },
        }, Ct);

        await ShouldBeProblemAsync(response, HttpStatusCode.UnprocessableEntity, "stories.chapter_inside_passage");
    }

    [Fact]
    public async Task WritePassage_TwiceAtOnce_SavesOneAndAnswersTheOther409()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        // Like a writer sending from two devices at once. Which 409 the loser gets depends on timing: if it loaded the
        // story after the winner saved, it is not its turn any more; if before, the winner's passage is in its place.
        var responses = await Task.WhenAll(
            WritePassageAsync(client, story.Id, OneParagraph(), Ct),
            WritePassageAsync(client, story.Id, OneParagraph(), Ct));

        responses.Select(r => r.StatusCode).Should().BeEquivalentTo([HttpStatusCode.Created, HttpStatusCode.Conflict]);
        var problem = await responses.Single(r => r.StatusCode == HttpStatusCode.Conflict).Content.ReadFromJsonAsync<ProblemBody>(Ct);
        problem!.Code.Should().BeOneOf("stories.not_your_turn", "stories.passage_already_written");
    }

    [Fact]
    public async Task WritePassage_WithoutToken_Returns401()
    {
        var owner = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(owner);

        var response = await WritePassageAsync(factory.CreateClient(), story.Id, OneParagraph(), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    public static TheoryData<string, string> MalformedPassages => new()
    {
        { "no segments", """{ "segments": [] }""" },
        { "segments left out", """{ }""" },
        { "21 segments", $$"""{ "segments": [{{string.Join(", ", Enumerable.Repeat("""{ "text": "Rain.", "seamAfter": "inline" }""", 21))}}] }""" },
        { "null segment", """{ "segments": [null] }""" },
        { "segments null", """{ "segments": null }""" },
        { "empty segment", """{ "segments": [{ "text": "", "seamAfter": "paragraph" }] }""" },
        { "blank segment", """{ "segments": [{ "text": "   ", "seamAfter": "paragraph" }] }""" },
        { "text left out", """{ "segments": [{ "seamAfter": "paragraph" }] }""" },
        { "segment of 5001 characters", $$"""{ "segments": [{ "text": "{{new string('a', 5001)}}", "seamAfter": "paragraph" }] }""" },
        { "seam after left out", """{ "segments": [{ "text": "Rain." }] }""" },
        { "seam after null", """{ "segments": [{ "text": "Rain.", "seamAfter": null }] }""" },
        { "unknown seam after", """{ "segments": [{ "text": "Rain.", "seamAfter": "page" }] }""" },
        { "seam after as a number", """{ "segments": [{ "text": "Rain.", "seamAfter": 7 }] }""" },
        { "unknown seam before", """{ "seamBefore": "page", "segments": [{ "text": "Rain.", "seamAfter": "paragraph" }] }""" },
        { "seam before as a number", """{ "seamBefore": 7, "segments": [{ "text": "Rain.", "seamAfter": "paragraph" }] }""" },
    };

    [Theory]
    [MemberData(nameof(MalformedPassages))]
    public async Task WritePassage_MalformedPassage_Returns400(string malformation, string body)
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        var response = await client.PostAsync(
            PassagesUrl(story.Id), new StringContent(body, Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, malformation);
    }

    [Theory]
    [InlineData("""{ "segments": [{ "text": "Rain." }] }""")]
    [InlineData("""{ "segments": [{ "text": "Rain.", "seamAfter": null }] }""")]
    public async Task WritePassage_WithoutSeamAfter_Returns400NamingTheField(string body)
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        var response = await client.PostAsync(
            PassagesUrl(story.Id), new StringContent(body, Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.Should().ContainKey("Segments[0].SeamAfter");
    }

    [Fact]
    public async Task WritePassage_20SegmentsOf5000Characters_Returns201()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        var response = await WritePassageAsync(client, story.Id, new
        {
            segments = Enumerable.Repeat(new { text = new string('a', 5000), seamAfter = "inline" }, 20),
        }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private static string PassagesUrl(Guid storyId) => $"/api/stories/{storyId}/passages";

    private static Task<HttpResponseMessage> WritePassageAsync(HttpClient client, Guid storyId, object body, CancellationToken cancellationToken)
        => client.PostAsJsonAsync(PassagesUrl(storyId), body, cancellationToken);

    private static object OneParagraph() => new { segments = new[] { new { text = "The lamp went out.", seamAfter = "paragraph" } } };

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(Ct);
        problem!.Code.Should().Be(code);
    }

    private static async Task<StoryBody> StartStoryAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/stories", new { title = "The Lighthouse Keeper" }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StoryBody>(Ct))!;
    }

    private sealed record ProblemBody(string Code);

    private sealed record StoryBody(Guid Id, WriterBody[] Writers);

    private sealed record WriterBody(Guid Id, bool IsYou);

    private sealed record PassageBody(int Number, Guid WriterId, string SeamBefore, SegmentBody[] Segments);

    private sealed record SegmentBody(string Text, string SeamAfter);
}
