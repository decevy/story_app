using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.IntegrationEvents;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests.Stories;

/// <summary>What other modules hear when a passage is written through the API.</summary>
public sealed class PassageWrittenTests(HostFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WritePassage_HumansTurn_PublishesPassageWrittenWithTheAiWriterNext()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await StartStoryAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/stories/{story.Id}/passages",
            new { segments = new[] { new { text = "The lamp went out.", seamAfter = "paragraph" } } },
            Ct);
        response.EnsureSuccessStatusCode();

        var heard = await factory.Services.GetRequiredService<HeardEvents>()
            .FirstAsync<PassageWritten>(e => e.StoryId == story.Id, Ct);
        var aiWriter = story.Writers.Single(w => w.Kind == "ai");
        heard.Should().Be(new PassageWritten(story.Id, 1, aiWriter.Id, WriterKind.Ai));
    }

    private static async Task<StoryBody> StartStoryAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/stories", new { title = "The Lighthouse Keeper" }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StoryBody>(Ct))!;
    }

    private sealed record StoryBody(Guid Id, WriterBody[] Writers);

    private sealed record WriterBody(Guid Id, string Kind);
}
