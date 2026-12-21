using AwesomeAssertions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Application;
using StoryApp.Modules.Stories.IntegrationEvents;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.AiWriting.IntegrationTests.AiTurns;

/// <summary>The AI writer's turn, as the writers of a story see it.</summary>
public sealed class AiTurnTests(AiWritingHostFactory factory)
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(10);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WritePassage_HumansTurn_AiWritesTheNextPassageAndTheTurnComesBack()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await client.StartStoryAsync(Ct);

        await client.WritePassageAsync(story.Id, OneSegment("The lamp went out at midnight.", "paragraph"), Ct);
        var read = await client.WaitForPassagesAsync(story.Id, 2, s_timeout, Ct);

        read.IsYourTurn.Should().BeTrue();
        var passage = read.Passages[1];
        passage.Number.Should().Be(2);
        passage.WriterId.Should().Be(read.Writers.Single(w => w.Kind == "ai").Id);
        passage.SeamBefore.Should().Be("paragraph");
        passage.Segments.Should().Equal(
            new SegmentBody("Footsteps sounded on the stairs.", "paragraph"),
            new SegmentBody("The keeper did not turn around.", "paragraph"));
    }

    [Fact]
    public async Task WritePassage_LaterTurn_ModelReadsTheTitleAndTheWholeStoryAsOneText()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await client.StartStoryAsync(Ct);
        await client.WritePassageAsync(story.Id, OneSegment("The lamp went out", "inline"), Ct);
        await client.WaitForPassagesAsync(story.Id, 2, s_timeout, Ct);

        // The AI writer's passage ended with a paragraph; this one carries on its last sentence instead.
        await client.WritePassageAsync(
            story.Id, new { seamBefore = "inline", segments = new[] { new { text = "Then the stairs were quiet.", seamAfter = "paragraph" } } }, Ct);
        await client.WaitForPassagesAsync(story.Id, 4, s_timeout, Ct);

        var requests = factory.Model.Requests.Where(r => r.Any(m => m.Text.Contains(story.Title, StringComparison.Ordinal))).ToList();
        requests.Should().HaveCount(2);
        var last = requests[^1];
        last.Select(m => m.Role).Should().Equal(ChatRole.System, ChatRole.User);
        last[0].Text.Should().Contain("language of the story");
        last[1].Text.Should().Be(
            $"Title: {story.Title}\n\n# Chapter 1\n\n" +
            "The lamp went out Footsteps sounded on the stairs.\n\n" +
            "The keeper did not turn around. Then the stairs were quiet.\n\n[after: paragraph]");
    }

    [Fact]
    public async Task WritePassage_AiAnswersWithASectionAndAChapterEnding_StoryHasThoseSeams()
    {
        await using var host = new ChapterEndingHost();
        await host.InitializeAsync();
        var client = await host.CreateSignedInClientAsync(Ct);
        var story = await client.StartStoryAsync(Ct);

        await client.WritePassageAsync(story.Id, OneSegment("The lamp went out", "paragraph"), Ct);
        await client.WaitForPassagesAsync(story.Id, 2, s_timeout, Ct);
        await client.WritePassageAsync(story.Id, OneSegment("Spring came.", "paragraph"), Ct);
        var read = await client.GetStoryAsync(story.Id, Ct);

        read.Passages[1].SeamBefore.Should().Be("inline");
        read.Passages[1].Segments.Should().Equal(
            new SegmentBody("at midnight.", "section"),
            new SegmentBody("By morning the keeper was gone.", "chapter"));
        read.Passages[2].SeamBefore.Should().Be("chapter");
    }

    [Fact]
    public async Task PassageWritten_SameTurnTwice_GivesOneAiPassage()
    {
        var client = await factory.CreateSignedInClientAsync(Ct);
        var story = await client.StartStoryAsync(Ct);
        await client.WritePassageAsync(story.Id, OneSegment("The lamp went out at midnight.", "paragraph"), Ct);
        var heard = factory.Services.GetRequiredService<HeardEvents>();
        var written = await heard.FirstAsync<PassageWritten>(e => e.StoryId == story.Id && e.PassageNumber == 1, Ct);
        await client.WaitForPassagesAsync(story.Id, 2, s_timeout, Ct);

        // The same event again, as a bus that delivers twice would. The bus delivers one event after the other, so once
        // the marker behind it is heard, the second job is done.
        var bus = factory.Services.GetRequiredService<IEventBus>();
        await bus.PublishAsync(written, Ct);
        var marker = new Marker(Guid.NewGuid());
        await bus.PublishAsync(marker, Ct);
        await heard.FirstAsync<Marker>(m => m == marker, Ct);

        var read = await client.GetStoryAsync(story.Id, Ct);
        read.Passages.Select(p => p.Number).Should().Equal(1, 2);
        read.IsYourTurn.Should().BeTrue();
    }

    private static object OneSegment(string text, string seamAfter) => new { segments = new[] { new { text, seamAfter } } };

    private sealed record Marker(Guid Id);

    /// <summary>A host of its own, because the project's shared host has a model with another answer.</summary>
    private sealed class ChapterEndingHost : HostFactory
    {
        protected override IChatClient? ChatClient { get; } = new FakeChatClient(
            "at midnight.\n\n***\n\nBy morning the keeper was gone.\n\n[before: inline, after: chapter]");
    }
}
